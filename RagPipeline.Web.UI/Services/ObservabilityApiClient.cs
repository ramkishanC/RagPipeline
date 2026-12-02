using System.Globalization;
using System.Net.Http.Json;
using RagPipeline.Application.DTOs.Admin;
using RagPipeline.Web.UI.DTOs.Common;

namespace RagPipeline.Web.UI.Services
{
    /// <summary>Typed client for RagPipeline.API's AdminController (dashboard KPIs + query audit log).</summary>
    public class ObservabilityApiClient : AuthorizedApiClientBase
    {
        public ObservabilityApiClient(IHttpClientFactory httpClientFactory, TokenAuthenticationStateProvider authStateProvider)
            : base(httpClientFactory, authStateProvider)
        {
        }

        public async Task<ApiResult<AdminDashboardResponse>> GetDashboardAsync(Guid knowledgeBaseId, DateTime? since, CancellationToken cancellationToken = default)
        {
            var client = await CreateAuthorizedClientAsync();
            var url = $"api/admin/dashboard?knowledgeBaseId={knowledgeBaseId}{SinceQueryPart(since)}";
            using var response = await client.GetAsync(url, cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                return new ApiResult<AdminDashboardResponse>(false, null, await ExtractErrorAsync(response, cancellationToken));
            }

            var result = await response.Content.ReadFromJsonAsync<AdminDashboardResponse>(cancellationToken: cancellationToken);
            return new ApiResult<AdminDashboardResponse>(true, result, null);
        }

        public async Task<ApiResult<List<QueryTelemetryResponse>>> GetRecentQueriesAsync(Guid knowledgeBaseId, DateTime? since, int limit = 50, CancellationToken cancellationToken = default)
        {
            var client = await CreateAuthorizedClientAsync();
            var url = $"api/admin/queries?knowledgeBaseId={knowledgeBaseId}&limit={limit}{SinceQueryPart(since)}";
            using var response = await client.GetAsync(url, cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                return new ApiResult<List<QueryTelemetryResponse>>(false, null, await ExtractErrorAsync(response, cancellationToken));
            }

            var result = await response.Content.ReadFromJsonAsync<List<QueryTelemetryResponse>>(cancellationToken: cancellationToken);
            return new ApiResult<List<QueryTelemetryResponse>>(true, result ?? [], null);
        }

        private static string SinceQueryPart(DateTime? since) =>
            since.HasValue ? $"&since={Uri.EscapeDataString(since.Value.ToString("o", CultureInfo.InvariantCulture))}" : string.Empty;
    }
}
