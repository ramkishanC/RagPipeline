using RagPipeline.Web.UI.Enums;

namespace RagPipeline.Web.UI.Components.Shared
{
    public partial class AlertMessage
    {
        [Parameter]
        public AlertVariant Variant { get; set; } = AlertVariant.Info;

        [Parameter]
        public string? Message { get; set; }

        [Parameter]
        public RenderFragment? ChildContent { get; set; }

        private bool HasContent => ChildContent is not null || !string.IsNullOrWhiteSpace(Message);

        private string CssClass => Variant switch
        {
            AlertVariant.Error => "alert-danger",
            AlertVariant.Success => "alert-success",
            AlertVariant.Warning => "alert-warning",
            _ => "alert-info"
        };
    }
}
