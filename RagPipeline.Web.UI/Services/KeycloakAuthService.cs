using RagPipeline.Application.DTOs.Auth;
using RagPipeline.Web.UI.DTOs.Auth;
using System.Net.Http.Json;
using System.Text.Json;

namespace RagPipeline.Web.UI.Services
{
    /// <summary>Authenticates against Keycloak directly (Resource Owner Password grant) and proxies registration through the API.</summary>
    public class KeycloakAuthService
    {
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly IConfiguration _configuration;

        public KeycloakAuthService(IHttpClientFactory httpClientFactory, IConfiguration configuration)
        {
            _httpClientFactory = httpClientFactory;
            _configuration = configuration;
        }

        public async Task<LoginResult> LoginAsync(string username, string password, CancellationToken cancellationToken = default)
        {
            var authority = _configuration["Keycloak:Authority"]
                ?? throw new InvalidOperationException("Keycloak:Authority is not configured.");
            var clientId = _configuration["Keycloak:ClientId"]
                ?? throw new InvalidOperationException("Keycloak:ClientId is not configured.");

            var client = _httpClientFactory.CreateClient("Keycloak");
            var tokenUrl = $"{authority}/protocol/openid-connect/token";

            var form = new Dictionary<string, string>
            {
                ["grant_type"] = "password",
                ["client_id"] = clientId,
                ["username"] = username,
                ["password"] = password,
                ["scope"] = "openid"
            };

            using var response = await client.PostAsync(tokenUrl, new FormUrlEncodedContent(form), cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                var errorBody = await response.Content.ReadAsStringAsync(cancellationToken);
                return new LoginResult { Success = false, Error = TryExtractKeycloakError(errorBody) ?? "Invalid username or password." };
            }

            var json = await response.Content.ReadFromJsonAsync<JsonElement>(cancellationToken: cancellationToken);
            var accessToken = json.GetProperty("access_token").GetString();

            if (string.IsNullOrWhiteSpace(accessToken))
            {
                return new LoginResult { Success = false, Error = "Keycloak did not return an access token." };
            }

            return new LoginResult { Success = true, AccessToken = accessToken };
        }

        public async Task<RegisterResult> RegisterAsync(UserRegistrationDto dto, CancellationToken cancellationToken = default)
        {
            var client = _httpClientFactory.CreateClient("RagApi");
            using var response = await client.PostAsJsonAsync("api/account/register", dto, cancellationToken);

            if (response.IsSuccessStatusCode)
            {
                return new RegisterResult { Success = true };
            }

            var errorBody = await response.Content.ReadAsStringAsync(cancellationToken);
            return new RegisterResult { Success = false, Error = TryExtractApiError(errorBody) ?? "Registration failed." };
        }

        private static string? TryExtractKeycloakError(string body)
        {
            try
            {
                using var doc = JsonDocument.Parse(body);
                if (doc.RootElement.TryGetProperty("error_description", out var desc))
                {
                    return desc.GetString();
                }
                if (doc.RootElement.TryGetProperty("error", out var err))
                {
                    return err.GetString();
                }
            }
            catch (JsonException)
            {
            }

            return null;
        }

        private static string? TryExtractApiError(string body)
        {
            try
            {
                using var doc = JsonDocument.Parse(body);
                if (doc.RootElement.TryGetProperty("message", out var message))
                {
                    var text = message.GetString();
                    if (doc.RootElement.TryGetProperty("details", out var details))
                    {
                        text += $" ({details.GetString()})";
                    }
                    return text;
                }
            }
            catch (JsonException)
            {
            }

            return string.IsNullOrWhiteSpace(body) ? null : body;
        }
    }
}
