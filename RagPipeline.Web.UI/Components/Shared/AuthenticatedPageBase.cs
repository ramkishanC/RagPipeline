using System.Security.Claims;

namespace RagPipeline.Web.UI.Components.Shared
{
    /// <summary>
    /// Base class for pages that require a signed-in user. Deliberately does NOT use
    /// [Authorize]/AuthorizeRouteView: those attach real ASP.NET Core endpoint metadata via
    /// MapRazorComponents, so the server-side AuthorizationMiddleware evaluates them on the raw
    /// HTTP request too — and since this app has no registered AddAuthentication() scheme (auth is
    /// a Blazor-circuit-only token from TokenAuthenticationStateProvider), that middleware's
    /// Challenge path crashes. Checking auth state here, inside the component lifecycle, never
    /// touches the HTTP pipeline.
    /// </summary>
    public abstract class AuthenticatedPageBase : ComponentBase
    {
        [Inject]
        protected TokenAuthenticationStateProvider AuthStateProvider { get; set; } = null!;

        [Inject]
        protected NavigationManager Navigation { get; set; } = null!;

        protected ClaimsPrincipal CurrentUser { get; private set; } = new(new ClaimsIdentity());

        protected override async Task OnInitializedAsync()
        {
            var state = await AuthStateProvider.GetAuthenticationStateAsync();

            if (state.User.Identity?.IsAuthenticated != true)
            {
                var returnUrl = Navigation.ToBaseRelativePath(Navigation.Uri);
                Navigation.NavigateTo($"login?returnUrl={Uri.EscapeDataString(returnUrl)}", replace: true);
                return;
            }

            CurrentUser = state.User;
            await OnAuthenticatedInitializedAsync();
        }

        protected virtual Task OnAuthenticatedInitializedAsync() => Task.CompletedTask;
    }
}
