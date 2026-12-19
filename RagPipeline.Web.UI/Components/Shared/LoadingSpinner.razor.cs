namespace RagPipeline.Web.UI.Components.Shared
{
    public partial class LoadingSpinner
    {
        [Parameter]
        public string? Text { get; set; }

        [Parameter]
        public bool Inline { get; set; } = true;
    }
}
