namespace RagPipeline.Web.UI.Components.Layout
{
    public partial class NavMenu
    {
        [Inject]
        private TokenAuthenticationStateProvider AuthStateProvider { get; set; } = null!;

        [Inject]
        private NavigationManager Navigation { get; set; } = null!;

        private async Task LogoutAsync()
        {
            await AuthStateProvider.MarkUserAsLoggedOutAsync();
            Navigation.NavigateTo("/login", forceLoad: false);
        }
    }
}
