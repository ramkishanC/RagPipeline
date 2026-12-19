using RagPipeline.Application.DTOs.Documents;

namespace RagPipeline.Web.UI.Components.Pages
{
    public partial class Documents : IAsyncDisposable
    {
        [Parameter]
        public Guid KbId { get; set; }

        [Inject]
        private KnowledgeBaseApiClient KnowledgeBaseApiClient { get; set; } = null!;

        [Inject]
        private DocumentApiClient DocumentApiClient { get; set; } = null!;

        [Inject]
        private WorkspaceShellState ShellState { get; set; } = null!;

        [Inject]
        private IJSRuntime JsRuntime { get; set; } = null!;

        private bool _isLoading = true;
        private bool _notFound;
        private string? _knowledgeBaseName;

        private List<DocumentResponse> _documents = [];
        private string? _loadError;
        private Guid? _expandedErrorDocId;

        private CancellationTokenSource? _pollCts;
        private bool _isPolling;

        // Upload form state
        private IBrowserFile? _stagedFile;
        private string _category = string.Empty;
        private readonly List<string> _tags = [];
        private string _tagInput = string.Empty;
        private string? _uploadError;
        private bool _isUploading;
        private bool _isDragOver;

        // Delete state
        private DocumentResponse? _pendingDelete;
        private bool _isDeleting;
        private string? _deleteError;

        private const long MaxFileSizeBytes = 10 * 1024 * 1024;
        private static readonly string[] AllowedExtensions = [".pdf", ".txt", ".md"];

        private bool HasActiveDocuments => _documents.Any(IsNonTerminal);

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

            await LoadDocumentsAsync();
            _isLoading = false;

            StartPollingIfNeeded();
        }

        private void OpenChat() => Navigation.NavigateTo($"knowledge-bases/{KbId}/chat");

        private async Task LoadDocumentsAsync()
        {
            var result = await DocumentApiClient.GetAllAsync(KbId);

            if (result.Success)
            {
                _documents = result.Value ?? [];
                _loadError = null;
            }
            else
            {
                _loadError = result.Error ?? "Failed to load documents.";
            }
        }

        private static bool IsNonTerminal(DocumentResponse d) =>
            d.Status.Equals("Pending", StringComparison.OrdinalIgnoreCase) ||
            d.Status.Equals("Processing", StringComparison.OrdinalIgnoreCase);

        private void StartPollingIfNeeded()
        {
            if (_isPolling || !HasActiveDocuments)
            {
                return;
            }

            _isPolling = true;
            ShellState.SetEngineBusy(true);
            _pollCts = new CancellationTokenSource();
            _ = PollAsync(_pollCts.Token);
        }

        private async Task PollAsync(CancellationToken cancellationToken)
        {
            try
            {
                using var timer = new PeriodicTimer(TimeSpan.FromSeconds(3));

                while (await timer.WaitForNextTickAsync(cancellationToken))
                {
                    await LoadDocumentsAsync();
                    await InvokeAsync(StateHasChanged);

                    if (!HasActiveDocuments)
                    {
                        break;
                    }
                }
            }
            catch (OperationCanceledException)
            {
                // Circuit/component disposed, or navigated away; stop polling.
            }
            finally
            {
                _isPolling = false;
                ShellState.SetEngineBusy(false);
                await InvokeAsync(StateHasChanged);
            }
        }

        private async Task RefreshAsync()
        {
            await LoadDocumentsAsync();
            StartPollingIfNeeded();
        }

        private void ToggleErrorDetail(Guid documentId) =>
            _expandedErrorDocId = _expandedErrorDocId == documentId ? null : documentId;

        // ---- Upload form ----

        private void OnDragOver() => _isDragOver = true;

        private void OnDragLeave() => _isDragOver = false;

        private void OnFileSelected(InputFileChangeEventArgs e)
        {
            _isDragOver = false;
            _uploadError = null;

            var file = e.File;
            var extension = Path.GetExtension(file.Name).ToLowerInvariant();

            if (!AllowedExtensions.Contains(extension))
            {
                _uploadError = "Only PDF, TXT and Markdown files are supported.";
                _stagedFile = null;
                return;
            }

            if (file.Size > MaxFileSizeBytes)
            {
                _uploadError = "File size cannot exceed 10 MB.";
                _stagedFile = null;
                return;
            }

            _stagedFile = file;
        }

        private void RemoveStagedFile() => _stagedFile = null;

        private void OnTagInputChanged(ChangeEventArgs e)
        {
            var value = e.Value?.ToString() ?? string.Empty;

            if (value.Contains(','))
            {
                var parts = value.Split(',');
                for (var i = 0; i < parts.Length - 1; i++)
                {
                    AddTag(parts[i]);
                }

                _tagInput = parts[^1];
                return;
            }

            _tagInput = value;
        }

        private void OnTagInputKeyDown(KeyboardEventArgs e)
        {
            if (e.Key == "Enter")
            {
                AddTag(_tagInput);
                _tagInput = string.Empty;
            }
        }

        private void AddTag(string raw)
        {
            var tag = raw.Trim();

            if (tag.Length == 0 || _tags.Any(t => string.Equals(t, tag, StringComparison.OrdinalIgnoreCase)))
            {
                return;
            }

            _tags.Add(tag);
        }

        private void RemoveTag(string tag) => _tags.Remove(tag);

        private async Task HandleUploadAsync()
        {
            if (_stagedFile is null)
            {
                _uploadError = "Select a file to upload.";
                return;
            }

            if (_tagInput.Trim().Length > 0)
            {
                AddTag(_tagInput);
                _tagInput = string.Empty;
            }

            _isUploading = true;
            _uploadError = null;

            var file = _stagedFile;

            await using (var stream = file.OpenReadStream(MaxFileSizeBytes))
            {
                var result = await DocumentApiClient.UploadAsync(
                    KbId,
                    stream,
                    file.Name,
                    string.IsNullOrWhiteSpace(file.ContentType) ? "application/octet-stream" : file.ContentType,
                    string.IsNullOrWhiteSpace(_category) ? null : _category.Trim(),
                    _tags);

                if (result.Success)
                {
                    if (result.Value is not null)
                    {
                        _documents.Insert(0, result.Value);
                    }

                    _stagedFile = null;
                    _category = string.Empty;
                    _tags.Clear();
                    _tagInput = string.Empty;

                    StartPollingIfNeeded();
                }
                else
                {
                    _uploadError = result.Error ?? "Failed to upload document.";
                }
            }

            _isUploading = false;
        }

        // ---- Delete ----

        private void RequestDelete(DocumentResponse document)
        {
            _pendingDelete = document;
            _deleteError = null;
        }

        private void CancelDelete()
        {
            if (_isDeleting)
            {
                return;
            }

            _pendingDelete = null;
        }

        private async Task ConfirmDeleteAsync()
        {
            if (_pendingDelete is null)
            {
                return;
            }

            _isDeleting = true;
            _deleteError = null;

            var result = await DocumentApiClient.DeleteAsync(_pendingDelete.Id);

            if (result.Success)
            {
                _documents.RemoveAll(d => d.Id == _pendingDelete.Id);
                _pendingDelete = null;
            }
            else
            {
                _deleteError = result.Error ?? "Failed to delete document.";
            }

            _isDeleting = false;
        }

        private async Task CopyIdAsync(Guid id)
        {
            try
            {
                await JsRuntime.InvokeVoidAsync("navigator.clipboard.writeText", id.ToString());
            }
            catch (JSException)
            {
                // Clipboard API unavailable (e.g. insecure context); ignore.
            }
        }

        private static (string Label, string CssClass) ExtensionBadge(string fileName)
        {
            var ext = Path.GetExtension(fileName).TrimStart('.').ToUpperInvariant();

            return ext switch
            {
                "PDF" => ("PDF", "ext-badge--rose"),
                "MD" => ("MD", "ext-badge--indigo"),
                _ => (ext.Length == 0 ? "TXT" : ext, "ext-badge--slate")
            };
        }

        private static string FormatSize(long bytes)
        {
            const double kb = 1024;
            const double mb = kb * 1024;

            return bytes >= mb
                ? $"{bytes / mb:0.#} MB"
                : $"{Math.Max(1, bytes / kb):0} KB";
        }

        private static string FormatId(Guid id)
        {
            var s = id.ToString("N");
            return $"{s[..8]}...{s[^4..]}";
        }

        public async ValueTask DisposeAsync()
        {
            if (_pollCts is not null)
            {
                await _pollCts.CancelAsync();
                _pollCts.Dispose();
            }

            ShellState.SetEngineBusy(false);
        }
    }
}
