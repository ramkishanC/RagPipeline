using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using RagPipeline.Application.DTOs.Conversations;
using RagPipeline.Application.DTOs.Feedback;
using RagPipeline.Application.DTOs.Search;
using RagPipeline.Web.UI.DTOs.Common;
using RagPipeline.Web.UI.Models;

namespace RagPipeline.Web.UI.Services
{
    /// <summary>Typed client for Conversations, Search/ask/stream (SSE) and Feedback.</summary>
    public class ChatApiClient : AuthorizedApiClientBase
    {
        private static readonly JsonSerializerOptions SseJsonOptions = new() { PropertyNameCaseInsensitive = true };

        public ChatApiClient(IHttpClientFactory httpClientFactory, TokenAuthenticationStateProvider authStateProvider)
            : base(httpClientFactory, authStateProvider)
        {
        }

        public async Task<ApiResult<List<ConversationResponse>>> GetConversationsAsync(Guid knowledgeBaseId, CancellationToken cancellationToken = default)
        {
            var client = await CreateAuthorizedClientAsync();
            using var response = await client.GetAsync($"api/conversations?knowledgeBaseId={knowledgeBaseId}", cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                return new ApiResult<List<ConversationResponse>>(false, null, await ExtractErrorAsync(response, cancellationToken));
            }

            var result = await response.Content.ReadFromJsonAsync<List<ConversationResponse>>(cancellationToken: cancellationToken);
            return new ApiResult<List<ConversationResponse>>(true, result ?? [], null);
        }

        public async Task<ApiResult<List<ChatMessageResponse>>> GetMessagesAsync(Guid conversationId, CancellationToken cancellationToken = default)
        {
            var client = await CreateAuthorizedClientAsync();
            using var response = await client.GetAsync($"api/conversations/{conversationId}/messages", cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                return new ApiResult<List<ChatMessageResponse>>(false, null, await ExtractErrorAsync(response, cancellationToken));
            }

            var result = await response.Content.ReadFromJsonAsync<List<ChatMessageResponse>>(cancellationToken: cancellationToken);
            return new ApiResult<List<ChatMessageResponse>>(true, result ?? [], null);
        }

        public async Task<ApiResult<bool>> DeleteConversationAsync(Guid id, CancellationToken cancellationToken = default)
        {
            var client = await CreateAuthorizedClientAsync();
            using var response = await client.DeleteAsync($"api/conversations/{id}", cancellationToken);

            if (response.StatusCode == HttpStatusCode.NotFound)
            {
                return new ApiResult<bool>(false, false, "Conversation not found.");
            }

            if (!response.IsSuccessStatusCode)
            {
                return new ApiResult<bool>(false, false, await ExtractErrorAsync(response, cancellationToken));
            }

            return new ApiResult<bool>(true, true, null);
        }

        public async Task<ApiResult<FeedbackResponse>> SubmitFeedbackAsync(SubmitFeedbackRequest request, CancellationToken cancellationToken = default)
        {
            var client = await CreateAuthorizedClientAsync();
            using var response = await client.PostAsJsonAsync("api/feedback", request, cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                return new ApiResult<FeedbackResponse>(false, null, await ExtractErrorAsync(response, cancellationToken));
            }

            var result = await response.Content.ReadFromJsonAsync<FeedbackResponse>(cancellationToken: cancellationToken);
            return new ApiResult<FeedbackResponse>(true, result, null);
        }

        /// <summary>
        /// Streams a cited answer via SSE, invoking <paramref name="onEvent"/> for every meta/chunk/sources
        /// payload as it arrives. Returns a failed result only when the request never started streaming at
        /// all (429 rate limit, 403 forbidden, 400 bad request — all returned by the API as a non-2xx
        /// response before any "data:" line is written). Once streaming begins, a cancellation of
        /// <paramref name="cancellationToken"/> (Stop Generation) throws OperationCanceledException instead
        /// of returning a failed result, so the caller can tell "stopped early" apart from "never started"
        /// and keep whatever partial text onEvent already delivered.
        /// </summary>
        public async Task<ApiResult<bool>> AskStreamAsync(AskRequest request, Func<SseChatEvent, Task> onEvent, CancellationToken cancellationToken)
        {
            var client = await CreateAuthorizedClientAsync();

            using var httpRequest = new HttpRequestMessage(HttpMethod.Post, "api/search/ask/stream")
            {
                Content = JsonContent.Create(request)
            };

            using var response = await client.SendAsync(httpRequest, HttpCompletionOption.ResponseHeadersRead, cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                return new ApiResult<bool>(false, false, await ExtractErrorAsync(response, cancellationToken));
            }

            await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
            using var reader = new StreamReader(stream);

            while (true)
            {
                var line = await reader.ReadLineAsync(cancellationToken);

                if (line is null)
                {
                    break;
                }

                if (string.IsNullOrEmpty(line) || !line.StartsWith("data: ", StringComparison.Ordinal))
                {
                    continue;
                }

                var data = line["data: ".Length..];

                if (data == "[DONE]")
                {
                    break;
                }

                SseChatEvent? evt;
                try
                {
                    evt = JsonSerializer.Deserialize<SseChatEvent>(data, SseJsonOptions);
                }
                catch (JsonException)
                {
                    continue;
                }

                if (evt is not null)
                {
                    await onEvent(evt);
                }
            }

            return new ApiResult<bool>(true, true, null);
        }
    }
}
