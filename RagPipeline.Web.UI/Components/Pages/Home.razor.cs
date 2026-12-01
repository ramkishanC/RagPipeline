namespace RagPipeline.Web.UI.Components.Pages
{
    public partial class Home
    {
        private string? _username;

        protected override Task OnAuthenticatedInitializedAsync()
        {
            _username = CurrentUser.FindFirst("preferred_username")?.Value;
            return Task.CompletedTask;
        }
    }
}
