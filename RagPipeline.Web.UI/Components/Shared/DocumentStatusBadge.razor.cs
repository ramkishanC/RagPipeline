namespace RagPipeline.Web.UI.Components.Shared
{
    public partial class DocumentStatusBadge
    {
        [Parameter, EditorRequired]
        public string Status { get; set; } = string.Empty;

        [Parameter]
        public string? ErrorMessage { get; set; }

        [Parameter]
        public EventCallback OnToggleDetail { get; set; }

        private bool IsFailed => string.Equals(Status, "Failed", StringComparison.OrdinalIgnoreCase);

        private (string Label, string CssClass, bool ShowSpinner) Display => Status switch
        {
            "Pending" => ("Queued", "status-pill--pending", true),
            "Processing" => ("Processing", "status-pill--processing", true),
            "Completed" => ("Ready", "status-pill--online", false),
            "Failed" => ("Failed", "status-pill--offline", false),
            _ => (Status, "status-pill--pending", false)
        };

        private Task HandleInfoClick() => OnToggleDetail.InvokeAsync();
    }
}
