namespace RagPipeline.Web.UI.Components.Pages
{
    public partial class Home
    {
        protected override Task OnAuthenticatedInitializedAsync()
        {
            Navigation.NavigateTo("/knowledge-bases", replace: true);
            return Task.CompletedTask;
        }
    }
}
