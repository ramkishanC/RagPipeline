using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.Server.ProtectedBrowserStorage;
using System.Security.Claims;
using System.Text;
using System.Text.Json;

namespace RagPipeline.Web.UI.Services
{
    public class TokenAuthenticationStateProvider : AuthenticationStateProvider
    {
        private const string StorageKey = "ragpipeline.access_token";
        private static readonly ClaimsPrincipal Anonymous = new(new ClaimsIdentity());

        private readonly ProtectedSessionStorage _sessionStorage;
        private readonly ProtectedLocalStorage _localStorage;
        private ClaimsPrincipal _currentUser = Anonymous;

        public TokenAuthenticationStateProvider(ProtectedSessionStorage sessionStorage, ProtectedLocalStorage localStorage)
        {
            _sessionStorage = sessionStorage;
            _localStorage = localStorage;
        }

        public string? CurrentToken { get; private set; }

        public override async Task<AuthenticationState> GetAuthenticationStateAsync()
        {
            if (CurrentToken is null)
            {
                await TryRestoreFromStorageAsync();
            }

            return new AuthenticationState(_currentUser);
        }

        /// <summary>Marks the session authenticated. When <paramref name="remember"/> is true the token survives a browser restart (local storage); otherwise it only survives the current browser session.</summary>
        public async Task MarkUserAsAuthenticatedAsync(string accessToken, bool remember)
        {
            ApplyToken(accessToken);

            if (remember)
            {
                await _localStorage.SetAsync(StorageKey, accessToken);
                await _sessionStorage.DeleteAsync(StorageKey);
            }
            else
            {
                await _sessionStorage.SetAsync(StorageKey, accessToken);
                await _localStorage.DeleteAsync(StorageKey);
            }

            NotifyAuthenticationStateChanged(GetAuthenticationStateAsync());
        }

        public async Task MarkUserAsLoggedOutAsync()
        {
            CurrentToken = null;
            _currentUser = Anonymous;

            await _sessionStorage.DeleteAsync(StorageKey);
            await _localStorage.DeleteAsync(StorageKey);

            NotifyAuthenticationStateChanged(GetAuthenticationStateAsync());
        }

        private async Task TryRestoreFromStorageAsync()
        {
            try
            {
                var local = await _localStorage.GetAsync<string>(StorageKey);
                if (local.Success && !string.IsNullOrWhiteSpace(local.Value))
                {
                    ApplyToken(local.Value);
                    return;
                }

                var session = await _sessionStorage.GetAsync<string>(StorageKey);
                if (session.Success && !string.IsNullOrWhiteSpace(session.Value))
                {
                    ApplyToken(session.Value);
                }
            }
            catch (InvalidOperationException)
            {
                // JS interop isn't available yet (static prerender); treated as anonymous for this pass.
            }
        }

        private void ApplyToken(string accessToken)
        {
            CurrentToken = accessToken;
            _currentUser = BuildPrincipal(accessToken);
        }

        private static ClaimsPrincipal BuildPrincipal(string accessToken)
        {
            var identity = new ClaimsIdentity(ParseClaims(accessToken), "Keycloak", "preferred_username", "roles");
            return new ClaimsPrincipal(identity);
        }

        private static List<Claim> ParseClaims(string jwt)
        {
            var claims = new List<Claim>();

            var parts = jwt.Split('.');
            if (parts.Length < 2)
            {
                return claims;
            }

            var json = Encoding.UTF8.GetString(Base64UrlDecode(parts[1]));
            using var doc = JsonDocument.Parse(json);

            foreach (var property in doc.RootElement.EnumerateObject())
            {
                if (property.Value.ValueKind == JsonValueKind.Array)
                {
                    foreach (var item in property.Value.EnumerateArray())
                    {
                        claims.Add(new Claim(property.Name, item.ToString()));
                    }
                }
                else
                {
                    claims.Add(new Claim(property.Name, property.Value.ToString()));
                }
            }

            return claims;
        }

        private static byte[] Base64UrlDecode(string input)
        {
            var padded = input.Replace('-', '+').Replace('_', '/');
            switch (padded.Length % 4)
            {
                case 2: padded += "=="; break;
                case 3: padded += "="; break;
            }

            return Convert.FromBase64String(padded);
        }
    }
}
