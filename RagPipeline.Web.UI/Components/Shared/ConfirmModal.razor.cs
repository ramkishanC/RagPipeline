namespace RagPipeline.Web.UI.Components.Shared
{
    /// <summary>Generic confirm/delete dialog. Reuses the global .modal-backdrop/.modal-panel*
    /// styling already established by the Knowledge Base Hub, so it needs no CSS of its own.</summary>
    public partial class ConfirmModal
    {
        [Parameter]
        public bool IsOpen { get; set; }

        [Parameter]
        public string Title { get; set; } = "Confirm";

        [Parameter]
        public RenderFragment? ChildContent { get; set; }

        [Parameter]
        public string ConfirmText { get; set; } = "Confirm";

        [Parameter]
        public string CancelText { get; set; } = "Cancel";

        [Parameter]
        public string BusyText { get; set; } = "Working...";

        [Parameter]
        public bool IsBusy { get; set; }

        /// <summary>True (default) styles the confirm button as a destructive/rose action; false uses the standard primary button.</summary>
        [Parameter]
        public bool IsDangerous { get; set; } = true;

        [Parameter]
        public EventCallback OnConfirm { get; set; }

        [Parameter]
        public EventCallback OnCancel { get; set; }

        private Task HandleConfirm() => IsBusy ? Task.CompletedTask : OnConfirm.InvokeAsync();

        private Task HandleCancel() => IsBusy ? Task.CompletedTask : OnCancel.InvokeAsync();
    }
}
