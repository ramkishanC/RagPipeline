using RagPipeline.Application.DTOs.Auth;

namespace RagPipeline.Web.UI.Components.Pages
{
    public partial class Register
    {
        [Inject]
        private KeycloakAuthService AuthService { get; set; } = null!;

        [Inject]
        private TokenAuthenticationStateProvider AuthStateProvider { get; set; } = null!;

        [Inject]
        private NavigationManager Navigation { get; set; } = null!;

        private readonly UserRegistrationDto _model = new();
        private string? _errorMessage;
        private bool _isBusy;
        private bool _success;

        protected override async Task OnInitializedAsync()
        {
            var state = await AuthStateProvider.GetAuthenticationStateAsync();
            if (state.User.Identity?.IsAuthenticated == true)
            {
                Navigation.NavigateTo("/knowledge-bases", replace: true);
            }
        }

        private async Task HandleRegisterAsync()
        {
            _isBusy = true;
            _errorMessage = null;

            var result = await AuthService.RegisterAsync(_model);

            if (result.Success)
            {
                _success = true;
            }
            else
            {
                _errorMessage = result.Error ?? "Registration failed.";
            }

            _isBusy = false;
        }
    }
}
