namespace RagPipeline.Web.UI.Components.Pages
{
    public partial class Login
    {
        [Inject]
        private KeycloakAuthService AuthService { get; set; } = null!;

        [Inject]
        private TokenAuthenticationStateProvider AuthStateProvider { get; set; } = null!;

        [Inject]
        private NavigationManager Navigation { get; set; } = null!;

        [Parameter]
        [SupplyParameterFromQuery]
        public string? ReturnUrl { get; set; }

        private readonly LoginModel _model = new();
        private string? _errorMessage;
        private bool _isBusy;
        private bool _showForgotPasswordInfo;
        private bool _showPassword;

        protected override async Task OnInitializedAsync()
        {
            var state = await AuthStateProvider.GetAuthenticationStateAsync();
            if (state.User.Identity?.IsAuthenticated == true)
            {
                Navigation.NavigateTo(ResolveReturnUrl(), replace: true);
            }
        }

        private void ToggleForgotPasswordInfo()
        {
            _showForgotPasswordInfo = !_showForgotPasswordInfo;
        }

        private void TogglePasswordVisibility()
        {
            _showPassword = !_showPassword;
        }

        private async Task HandleLoginAsync()
        {
            _isBusy = true;
            _errorMessage = null;

            var result = await AuthService.LoginAsync(_model.Username, _model.Password);

            if (result.Success && result.AccessToken is not null)
            {
                await AuthStateProvider.MarkUserAsAuthenticatedAsync(result.AccessToken, _model.RememberMe);
                Navigation.NavigateTo(ResolveReturnUrl(), forceLoad: false);
                return;
            }

            _errorMessage = result.Error ?? "Sign in failed.";
            _isBusy = false;
        }

        private string ResolveReturnUrl()
        {
            if (string.IsNullOrWhiteSpace(ReturnUrl))
            {
                return "/knowledge-bases";
            }

            // Only allow relative, in-app paths — a crafted absolute/protocol-relative
            // returnUrl would otherwise be an open-redirect vector.
            if (ReturnUrl.Contains("://", StringComparison.Ordinal) || ReturnUrl.StartsWith("//", StringComparison.Ordinal))
            {
                return "/knowledge-bases";
            }

            return ReturnUrl.StartsWith('/') ? ReturnUrl : $"/{ReturnUrl}";
        }

        private sealed class LoginModel
        {
            [Required]
            public string Username { get; set; } = string.Empty;

            [Required]
            public string Password { get; set; } = string.Empty;

            public bool RememberMe { get; set; }
        }
    }
}
