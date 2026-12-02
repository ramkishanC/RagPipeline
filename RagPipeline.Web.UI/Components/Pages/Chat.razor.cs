using RagPipeline.Application.DTOs.Conversations;
using RagPipeline.Application.DTOs.Feedback;
using RagPipeline.Application.DTOs.Search;
using RagPipeline.Web.UI.Models;

namespace RagPipeline.Web.UI.Components.Pages
{
    public partial class Chat : IAsyncDisposable
    {
        [Parameter]
        public Guid KbId { get; set; }

        [Inject]
        private KnowledgeBaseApiClient KnowledgeBaseApiClient { get; set; } = null!;

        [Inject]
        private ChatApiClient ChatApiClient { get; set; } = null!;

        [Inject]
        private WorkspaceShellState ShellState { get; set; } = null!;

        [Inject]
        private IJSRuntime JsRuntime { get; set; } = null!;

        private bool _isLoading = true;
        private bool _notFound;
        private string? _knowledgeBaseName;

        private List<ConversationResponse> _conversations = [];
        private string? _conversationsLoadError;
        private Guid? _activeConversationId;
        private bool _isLoadingMessages;
        private bool _showHistoryDrawer;

        private List<UiChatMessage> _messages = [];

        private bool _isStreaming;
        private CancellationTokenSource? _streamCts;

        private string _composerText = string.Empty;

        // Search settings (AskRequest fields not covered by the composer itself)
        private string _category = string.Empty;
        private string _tagsText = string.Empty;
        private int _topK = 5;
        private double _vectorWeight = 1.0;
        private double _keywordWeight = 1.0;
        private int _contextWindowSize = 1;
        private bool _showSettingsPopover;

        private ConversationResponse? _pendingDeleteConversation;
        private bool _isDeletingConversation;
        private string? _deleteConversationError;

        private ElementReference _threadContainerRef;
        private ElementReference _composerTextareaRef;
        private IJSObjectReference? _chatScrollModule;
        private DotNetObjectReference<Chat>? _dotNetRef;
        private bool _composerAttached;
        private bool _pendingScroll;
        private bool _forceScroll;

        private static readonly string[] StarterPrompts =
        [
            "Summarize the key architecture decisions",
            "What technologies are used?",
            "List deployment prerequisites",
        ];

        private bool CanSend => !_isStreaming && !string.IsNullOrWhiteSpace(_composerText);

        private bool HasNonDefaultSettings =>
            _topK != 5 ||
            !string.IsNullOrWhiteSpace(_category) ||
            !string.IsNullOrWhiteSpace(_tagsText) ||
            Math.Abs(_vectorWeight - 1.0) > 0.001 ||
            Math.Abs(_keywordWeight - 1.0) > 0.001 ||
            _contextWindowSize != 1;

        protected override async Task OnAuthenticatedInitializedAsync()
        {
            var kbResult = await KnowledgeBaseApiClient.GetByIdAsync(KbId);

            if (!kbResult.Success || kbResult.Value is null)
            {
                _notFound = true;
                _isLoading = false;
                return;
            }

            _knowledgeBaseName = kbResult.Value.Name;
            ShellState.SetActiveKnowledgeBase(kbResult.Value.Id, kbResult.Value.Name);

            await LoadConversationsAsync();
            _isLoading = false;
        }

        protected override async Task OnAfterRenderAsync(bool firstRender)
        {
            if (firstRender)
            {
                _dotNetRef = DotNetObjectReference.Create(this);
                _chatScrollModule = await JsRuntime.InvokeAsync<IJSObjectReference>("import", "./js/chatScroll.js");
            }

            if (!_composerAttached && !_isLoading && !_notFound && _chatScrollModule is not null)
            {
                _composerAttached = true;
                await _chatScrollModule.InvokeVoidAsync("initComposer", _composerTextareaRef, _dotNetRef);
            }

            if (_pendingScroll && _chatScrollModule is not null)
            {
                _pendingScroll = false;
                var force = _forceScroll;
                _forceScroll = false;
                await _chatScrollModule.InvokeVoidAsync("scrollToBottomIfNearEnd", _threadContainerRef, force);
            }
        }

        private async Task LoadConversationsAsync()
        {
            var result = await ChatApiClient.GetConversationsAsync(KbId);

            if (result.Success)
            {
                _conversations = result.Value ?? [];
                _conversationsLoadError = null;
            }
            else
            {
                _conversationsLoadError = result.Error;
            }
        }

        private void OpenDocumentStudio() => Navigation.NavigateTo($"knowledge-bases/{KbId}/documents");

        private void ToggleHistoryDrawer() => _showHistoryDrawer = !_showHistoryDrawer;

        // ---- Conversations ----

        private void StartNewChat()
        {
            if (_isStreaming)
            {
                return;
            }

            _activeConversationId = null;
            _messages = [];
            _showHistoryDrawer = false;
        }

        private async Task SelectConversationAsync(Guid conversationId)
        {
            if (_isStreaming || _activeConversationId == conversationId)
            {
                return;
            }

            _activeConversationId = conversationId;
            _showHistoryDrawer = false;
            _isLoadingMessages = true;
            _messages = [];
            StateHasChanged();

            var result = await ChatApiClient.GetMessagesAsync(conversationId);

            if (result.Success)
            {
                _messages = (result.Value ?? []).Select(MapHistoryMessage).ToList();
            }

            _isLoadingMessages = false;
            _forceScroll = true;
            _pendingScroll = true;
        }

        private static UiChatMessage MapHistoryMessage(ChatMessageResponse response)
        {
            var message = new UiChatMessage { Id = response.Id, Role = response.Role };
            message.SetContent(response.Content);
            message.Sources = response.Sources;
            return message;
        }

        private void RequestDeleteConversation(ConversationResponse conversation)
        {
            _pendingDeleteConversation = conversation;
            _deleteConversationError = null;
        }

        private void CancelDeleteConversation()
        {
            if (_isDeletingConversation)
            {
                return;
            }

            _pendingDeleteConversation = null;
        }

        private async Task ConfirmDeleteConversationAsync()
        {
            if (_pendingDeleteConversation is null)
            {
                return;
            }

            _isDeletingConversation = true;
            _deleteConversationError = null;

            var deletedId = _pendingDeleteConversation.Id;
            var result = await ChatApiClient.DeleteConversationAsync(deletedId);

            if (result.Success)
            {
                var wasActive = _activeConversationId == deletedId;
                _conversations.RemoveAll(c => c.Id == deletedId);
                _pendingDeleteConversation = null;

                if (wasActive)
                {
                    StartNewChat();
                }
            }
            else
            {
                _deleteConversationError = result.Error ?? "Failed to delete conversation.";
            }

            _isDeletingConversation = false;
        }

        // ---- Sending / streaming ----

        [JSInvokable]
        public async Task OnComposerEnterPressed()
        {
            if (CanSend)
            {
                await SendCurrentComposerTextAsync();
            }
        }

        private async Task SendCurrentComposerTextAsync()
        {
            var query = _composerText.Trim();
            _composerText = string.Empty;
            await SendAsync(query);
        }

        private Task SendStarterPromptAsync(string prompt) => SendAsync(prompt);

        private async Task SendAsync(string query)
        {
            if (_isStreaming || string.IsNullOrWhiteSpace(query))
            {
                return;
            }

            var userMessage = new UiChatMessage { Role = "user" };
            userMessage.SetContent(query);
            _messages.Add(userMessage);
            _forceScroll = true;
            _pendingScroll = true;
            StateHasChanged();

            await StreamAssistantResponseAsync(query);
        }

        private async Task RetryAsync(UiChatMessage failedMessage)
        {
            if (_isStreaming || failedMessage.SourceQuery is null)
            {
                return;
            }

            _messages.Remove(failedMessage);
            await StreamAssistantResponseAsync(failedMessage.SourceQuery);
        }

        private async Task StreamAssistantResponseAsync(string query)
        {
            var assistantMessage = new UiChatMessage { Role = "assistant", IsStreaming = true, SourceQuery = query };
            _messages.Add(assistantMessage);
            _isStreaming = true;
            ShellState.SetEngineBusy(true);
            _forceScroll = true;
            _pendingScroll = true;
            StateHasChanged();

            var wasNewConversation = _activeConversationId is null;

            var request = new AskRequest
            {
                KnowledgeBaseId = KbId,
                ConversationId = _activeConversationId,
                Query = query,
                TopK = _topK,
                Category = string.IsNullOrWhiteSpace(_category) ? null : _category.Trim(),
                Tags = ParseTags(_tagsText),
                VectorWeight = _vectorWeight,
                KeywordWeight = _keywordWeight,
                ContextWindowSize = _contextWindowSize,
            };

            _streamCts = new CancellationTokenSource();

            try
            {
                var result = await ChatApiClient.AskStreamAsync(
                    request,
                    evt => HandleSseEventAsync(evt, assistantMessage, query, wasNewConversation),
                    _streamCts.Token);

                if (!result.Success)
                {
                    assistantMessage.ErrorMessage = result.Error ?? "Failed to get a response.";
                }
            }
            catch (OperationCanceledException)
            {
                // Stop Generation — keep whatever partial text already streamed in.
            }
            finally
            {
                assistantMessage.IsStreaming = false;
                _isStreaming = false;
                ShellState.SetEngineBusy(false);
                _streamCts?.Dispose();
                _streamCts = null;
                await InvokeAsync(StateHasChanged);
            }
        }

        private async Task HandleSseEventAsync(SseChatEvent evt, UiChatMessage assistantMessage, string query, bool wasNewConversation)
        {
            switch (evt.Type)
            {
                case "meta":
                    if (evt.ConversationId is { } conversationId)
                    {
                        _activeConversationId = conversationId;

                        if (wasNewConversation)
                        {
                            var title = query.Length > 50 ? query[..50] + "..." : query;
                            _conversations.Insert(0, new ConversationResponse
                            {
                                Id = conversationId,
                                KnowledgeBaseId = KbId,
                                Title = title,
                                CreatedAt = DateTime.UtcNow,
                            });
                        }
                    }

                    if (!string.IsNullOrWhiteSpace(evt.RewrittenQuery) &&
                        !string.Equals(evt.RewrittenQuery.Trim(), query.Trim(), StringComparison.OrdinalIgnoreCase))
                    {
                        assistantMessage.RewrittenQuery = evt.RewrittenQuery;
                    }
                    break;

                case "chunk":
                    if (evt.Text is not null)
                    {
                        assistantMessage.AppendContent(evt.Text);
                    }

                    if (evt.MessageId is { } chunkMessageId)
                    {
                        assistantMessage.Id = chunkMessageId;
                    }

                    _pendingScroll = true;
                    break;

                case "sources":
                    if (evt.MessageId is { } sourcesMessageId)
                    {
                        assistantMessage.Id = sourcesMessageId;
                    }

                    assistantMessage.CitationsValid = evt.CitationsValid;
                    assistantMessage.Sources = evt.Sources ?? [];
                    _pendingScroll = true;
                    break;
            }

            await InvokeAsync(StateHasChanged);
        }

        private void StopGeneration() => _streamCts?.Cancel();

        private static List<string>? ParseTags(string text)
        {
            var tags = text.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToList();
            return tags.Count > 0 ? tags : null;
        }

        // ---- Search settings popover ----

        private void ToggleSettingsPopover() => _showSettingsPopover = !_showSettingsPopover;

        private void CloseSettingsPopover() => _showSettingsPopover = false;

        private void ResetSettings()
        {
            _category = string.Empty;
            _tagsText = string.Empty;
            _topK = 5;
            _vectorWeight = 1.0;
            _keywordWeight = 1.0;
            _contextWindowSize = 1;
        }

        // ---- Message actions ----

        private async Task CopyMessageAsync(UiChatMessage message)
        {
            try
            {
                await JsRuntime.InvokeVoidAsync("navigator.clipboard.writeText", message.Content);
                message.CopyConfirmed = true;
                StateHasChanged();
                await Task.Delay(1500);
                message.CopyConfirmed = false;
                StateHasChanged();
            }
            catch (JSException)
            {
                // Clipboard API unavailable (e.g. insecure context); ignore.
            }
        }

        private void ShowThumbsDownComment(UiChatMessage message) => message.ShowFeedbackCommentBox = true;

        private Task SubmitThumbsUpAsync(UiChatMessage message) => SubmitFeedbackAsync(message, true, null);

        private Task SubmitThumbsDownAsync(UiChatMessage message) =>
            SubmitFeedbackAsync(message, false, string.IsNullOrWhiteSpace(message.FeedbackComment) ? null : message.FeedbackComment.Trim());

        private async Task SubmitFeedbackAsync(UiChatMessage message, bool isHelpful, string? comment)
        {
            if (message.IsSubmittingFeedback || message.FeedbackIsHelpful.HasValue)
            {
                return;
            }

            message.IsSubmittingFeedback = true;
            StateHasChanged();

            var request = new SubmitFeedbackRequest
            {
                KnowledgeBaseId = KbId,
                ConversationId = _activeConversationId,
                ChatMessageId = message.Id,
                Question = FindPrecedingUserQuery(message),
                Answer = message.Content,
                Sources = message.Sources,
                IsHelpful = isHelpful,
                Comment = comment,
            };

            var result = await ChatApiClient.SubmitFeedbackAsync(request);

            if (result.Success)
            {
                message.FeedbackIsHelpful = isHelpful;
                message.ShowFeedbackCommentBox = false;
            }

            message.IsSubmittingFeedback = false;
            StateHasChanged();
        }

        private string? FindPrecedingUserQuery(UiChatMessage assistantMessage)
        {
            var index = _messages.IndexOf(assistantMessage);

            for (var i = index - 1; i >= 0; i--)
            {
                if (_messages[i].Role == "user")
                {
                    return _messages[i].Content;
                }
            }

            return assistantMessage.SourceQuery;
        }

        public async ValueTask DisposeAsync()
        {
            if (_streamCts is not null)
            {
                await _streamCts.CancelAsync();
                _streamCts.Dispose();
            }

            ShellState.SetEngineBusy(false);

            if (_chatScrollModule is not null)
            {
                try
                {
                    await _chatScrollModule.DisposeAsync();
                }
                catch (JSDisconnectedException)
                {
                    // Circuit already gone; nothing to clean up client-side.
                }
            }

            _dotNetRef?.Dispose();
        }
    }
}
