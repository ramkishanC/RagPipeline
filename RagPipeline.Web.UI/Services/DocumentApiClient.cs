using RagPipeline.Application.DTOs.Documents;
using RagPipeline.Web.UI.DTOs.Common;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;

namespace RagPipeline.Web.UI.Services
{
    /// <summary>Typed client for RagPipeline.API's DocumentsController (api/documents).</summary>
    public class DocumentApiClient : AuthorizedApiClientBase
    {
        public DocumentApiClient(IHttpClientFactory httpClientFactory, TokenAuthenticationStateProvider authStateProvider)
            : base(httpClientFactory, authStateProvider)
        {
        }

        public async Task<ApiResult<List<DocumentResponse>>> GetAllAsync(Guid knowledgeBaseId, CancellationToken cancellationToken = default)
        {
            var client = await CreateAuthorizedClientAsync();
            using var response = await client.GetAsync($"api/documents?knowledgeBaseId={knowledgeBaseId}", cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                return new ApiResult<List<DocumentResponse>>(false, null, await ExtractErrorAsync(response, cancellationToken));
            }

            var result = await response.Content.ReadFromJsonAsync<List<DocumentResponse>>(cancellationToken: cancellationToken);
            return new ApiResult<List<DocumentResponse>>(true, result ?? [], null);
        }

        public async Task<ApiResult<DocumentResponse>> UploadAsync(
            Guid knowledgeBaseId,
            Stream fileStream,
            string fileName,
            string contentType,
            string? category,
            IReadOnlyList<string> tags,
            CancellationToken cancellationToken = default)
        {
            var client = await CreateAuthorizedClientAsync();

            using var content = new MultipartFormDataContent();
            var streamContent = new StreamContent(fileStream);
            streamContent.Headers.ContentType = MediaTypeHeaderValue.TryParse(contentType, out var parsed)
                ? parsed
                : new MediaTypeHeaderValue("application/octet-stream");

            content.Add(streamContent, "file", fileName);

            if (!string.IsNullOrWhiteSpace(category))
            {
                content.Add(new StringContent(category), "category");
            }

            foreach (var tag in tags)
            {
                content.Add(new StringContent(tag), "tags");
            }

            using var response = await client.PostAsync($"api/documents?knowledgeBaseId={knowledgeBaseId}", content, cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                return new ApiResult<DocumentResponse>(false, null, await ExtractErrorAsync(response, cancellationToken));
            }

            var result = await response.Content.ReadFromJsonAsync<DocumentResponse>(cancellationToken: cancellationToken);
            return new ApiResult<DocumentResponse>(true, result, null);
        }

        public async Task<ApiResult<bool>> DeleteAsync(Guid id, CancellationToken cancellationToken = default)
        {
            var client = await CreateAuthorizedClientAsync();
            using var response = await client.DeleteAsync($"api/documents/{id}", cancellationToken);

            if (response.StatusCode == HttpStatusCode.NotFound)
            {
                return new ApiResult<bool>(false, false, "Document not found.");
            }

            if (!response.IsSuccessStatusCode)
            {
                return new ApiResult<bool>(false, false, await ExtractErrorAsync(response, cancellationToken));
            }

            return new ApiResult<bool>(true, true, null);
        }
    }
}
