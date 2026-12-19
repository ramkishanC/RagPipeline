using RagPipeline.Application.DTOs.KnowledgeBases;
using RagPipeline.Web.UI.DTOs.Common;
using System.Net;
using System.Net.Http.Json;

namespace RagPipeline.Web.UI.Services
{
    /// <summary>Typed client for RagPipeline.API's KnowledgeBaseController (route is singular: api/knowledgebase).</summary>
    public class KnowledgeBaseApiClient : AuthorizedApiClientBase
    {
        public KnowledgeBaseApiClient(IHttpClientFactory httpClientFactory, TokenAuthenticationStateProvider authStateProvider)
            : base(httpClientFactory, authStateProvider)
        {
        }

        public async Task<ApiResult<List<KnowledgeBaseResponse>>> GetAllAsync(CancellationToken cancellationToken = default)
        {
            var client = await CreateAuthorizedClientAsync();
            using var response = await client.GetAsync("api/knowledgebase", cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                return new ApiResult<List<KnowledgeBaseResponse>>(false, null, await ExtractErrorAsync(response, cancellationToken));
            }

            var result = await response.Content.ReadFromJsonAsync<List<KnowledgeBaseResponse>>(cancellationToken: cancellationToken);
            return new ApiResult<List<KnowledgeBaseResponse>>(true, result ?? [], null);
        }

        public async Task<ApiResult<KnowledgeBaseResponse>> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
        {
            var client = await CreateAuthorizedClientAsync();
            using var response = await client.GetAsync($"api/knowledgebase/{id}", cancellationToken);

            if (response.StatusCode == HttpStatusCode.NotFound)
            {
                return new ApiResult<KnowledgeBaseResponse>(false, null, "Knowledge base not found.");
            }

            if (!response.IsSuccessStatusCode)
            {
                return new ApiResult<KnowledgeBaseResponse>(false, null, await ExtractErrorAsync(response, cancellationToken));
            }

            var result = await response.Content.ReadFromJsonAsync<KnowledgeBaseResponse>(cancellationToken: cancellationToken);
            return new ApiResult<KnowledgeBaseResponse>(true, result, null);
        }

        public async Task<ApiResult<KnowledgeBaseResponse>> CreateAsync(string name, CancellationToken cancellationToken = default)
        {
            var client = await CreateAuthorizedClientAsync();
            using var response = await client.PostAsJsonAsync("api/knowledgebase", new CreateKnowledgeBaseRequest { Name = name }, cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                return new ApiResult<KnowledgeBaseResponse>(false, null, await ExtractErrorAsync(response, cancellationToken));
            }

            var result = await response.Content.ReadFromJsonAsync<KnowledgeBaseResponse>(cancellationToken: cancellationToken);
            return new ApiResult<KnowledgeBaseResponse>(true, result, null);
        }

        public async Task<ApiResult<bool>> DeleteAsync(Guid id, CancellationToken cancellationToken = default)
        {
            var client = await CreateAuthorizedClientAsync();
            using var response = await client.DeleteAsync($"api/knowledgebase/{id}", cancellationToken);

            if (response.StatusCode == HttpStatusCode.NotFound)
            {
                return new ApiResult<bool>(false, false, "Knowledge base not found.");
            }

            if (!response.IsSuccessStatusCode)
            {
                return new ApiResult<bool>(false, false, await ExtractErrorAsync(response, cancellationToken));
            }

            return new ApiResult<bool>(true, true, null);
        }
    }
}
