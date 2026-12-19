namespace RagPipeline.Web.UI.Components.Layout
{
    public partial class AuthLayout
    {
        [Inject]
        private NavigationManager Navigation { get; set; } = null!;

        private bool IsRegisterPage =>
            Navigation.ToBaseRelativePath(Navigation.Uri).StartsWith("register", StringComparison.OrdinalIgnoreCase);
    }
}
