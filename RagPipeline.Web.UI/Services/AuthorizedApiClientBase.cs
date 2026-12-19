using System.Net.Http.Headers;
using System.Text.Json;

namespace RagPipeline.Web.UI.Services
{
    /// <summary>Base for typed API clients that need the current circuit's Keycloak token attached to
    /// every request, plus shared error-body parsing (the API returns either a plain JSON string for
    /// 400s or an {message} object for 403s).</summary>
    public abstract class AuthorizedApiClientBase
    {
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly TokenAuthenticationStateProvider _authStateProvider;

        protected AuthorizedApiClientBase(IHttpClientFactory httpClientFactory, TokenAuthenticationStateProvider authStateProvider)
        {
            _httpClientFactory = httpClientFactory;
            _authStateProvider = authStateProvider;
        }

        /// <summary>
        /// Returns a fresh HttpClient wrapper (safe per-call — only the underlying pooled handler is
        /// shared) with the current circuit's Keycloak token attached. Deliberately NOT done via a
        /// DelegatingHandler added through AddHttpMessageHandler: IHttpClientFactory builds and pools
        /// that handler chain in its own internal scope, separate from this (per-circuit, Scoped)
        /// TokenAuthenticationStateProvider — so a handler would see a different, token-less instance
        /// and every call would silently go out unauthenticated (401).
        /// </summary>
        protected async Task<HttpClient> CreateAuthorizedClientAsync()
        {
            // Ensures the token is restored from browser storage even on the first authenticated call of the circuit.
            await _authStateProvider.GetAuthenticationStateAsync();

            var client = _httpClientFactory.CreateClient("RagApi");

            if (_authStateProvider.CurrentToken is { } token)
            {
                client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
            }

            return client;
        }

        protected static async Task<string> ExtractErrorAsync(HttpResponseMessage response, CancellationToken cancellationToken)
        {
            var body = await response.Content.ReadAsStringAsync(cancellationToken);

            if (string.IsNullOrWhiteSpace(body))
            {
                return $"Request failed ({(int)response.StatusCode}).";
            }

            try
            {
                using var doc = JsonDocument.Parse(body);

                if (doc.RootElement.ValueKind == JsonValueKind.String)
                {
                    return doc.RootElement.GetString() ?? body;
                }

                if (doc.RootElement.ValueKind == JsonValueKind.Object &&
                    doc.RootElement.TryGetProperty("message", out var message))
                {
                    return message.GetString() ?? body;
                }
            }
            catch (JsonException)
            {
            }

            return body;
        }
    }
}
