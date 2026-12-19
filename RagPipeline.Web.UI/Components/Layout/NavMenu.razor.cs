namespace RagPipeline.Web.UI.Components.Layout
{
    public partial class NavMenu : IDisposable
    {
        [Inject]
        private TokenAuthenticationStateProvider AuthStateProvider { get; set; } = null!;

        [Inject]
        private NavigationManager Navigation { get; set; } = null!;

        [Inject]
        private SidebarState SidebarState { get; set; } = null!;

        [Inject]
        private WorkspaceShellState ShellState { get; set; } = null!;

        private string? _displayName;
        private string? _email;
        private string _initials = "U";

        protected override async Task OnInitializedAsync()
        {
            var state = await AuthStateProvider.GetAuthenticationStateAsync();
            var user = state.User;

            _displayName = user.FindFirst("name")?.Value ?? user.FindFirst("preferred_username")?.Value;
            _email = user.FindFirst("email")?.Value;
            _initials = ComputeInitials(_displayName);

            SidebarState.OnChange += StateHasChanged;
            ShellState.OnChange += StateHasChanged;
            Navigation.LocationChanged += OnLocationChanged;
        }

        private static string ComputeInitials(string? displayName)
        {
            if (string.IsNullOrWhiteSpace(displayName))
            {
                return "U";
            }

            var parts = displayName.Split(' ', StringSplitOptions.RemoveEmptyEntries);

            if (parts.Length >= 2)
            {
                return $"{parts[0][0]}{parts[1][0]}".ToUpperInvariant();
            }

            return parts[0].Length >= 2 ? parts[0][..2].ToUpperInvariant() : parts[0].ToUpperInvariant();
        }

        private void ToggleCollapse() => SidebarState.ToggleCollapsed();

        private void OnLocationChanged(object? sender, LocationChangedEventArgs e) => SidebarState.CloseMobile();

        private async Task LogoutAsync()
        {
            await AuthStateProvider.MarkUserAsLoggedOutAsync();
            Navigation.NavigateTo("/login", forceLoad: false);
        }

        public void Dispose()
        {
            SidebarState.OnChange -= StateHasChanged;
            ShellState.OnChange -= StateHasChanged;
            Navigation.LocationChanged -= OnLocationChanged;
        }
    }
}
