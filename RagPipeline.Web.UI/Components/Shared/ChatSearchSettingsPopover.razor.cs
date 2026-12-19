namespace RagPipeline.Web.UI.Components.Shared
{
    public partial class ChatSearchSettingsPopover
    {
        [Parameter]
        public bool IsOpen { get; set; }

        [Parameter]
        public string Category { get; set; } = string.Empty;

        [Parameter]
        public EventCallback<string> CategoryChanged { get; set; }

        [Parameter]
        public string TagsText { get; set; } = string.Empty;

        [Parameter]
        public EventCallback<string> TagsTextChanged { get; set; }

        [Parameter]
        public int TopK { get; set; } = 5;

        [Parameter]
        public EventCallback<int> TopKChanged { get; set; }

        [Parameter]
        public double VectorWeight { get; set; } = 1.0;

        [Parameter]
        public EventCallback<double> VectorWeightChanged { get; set; }

        [Parameter]
        public double KeywordWeight { get; set; } = 1.0;

        [Parameter]
        public EventCallback<double> KeywordWeightChanged { get; set; }

        /// <summary>0/1/2 only — ContextExpansionService clamps anything higher to 2 server-side, so a
        /// "3" option would silently behave like "2".</summary>
        [Parameter]
        public int ContextWindowSize { get; set; } = 1;

        [Parameter]
        public EventCallback<int> ContextWindowSizeChanged { get; set; }

        [Parameter]
        public EventCallback OnClose { get; set; }

        [Parameter]
        public EventCallback OnReset { get; set; }

        private Task HandleCategoryInput(ChangeEventArgs e) => CategoryChanged.InvokeAsync(e.Value?.ToString() ?? string.Empty);

        private Task HandleTagsInput(ChangeEventArgs e) => TagsTextChanged.InvokeAsync(e.Value?.ToString() ?? string.Empty);

        private Task HandleTopKInput(ChangeEventArgs e) =>
            int.TryParse(e.Value?.ToString(), out var value) ? TopKChanged.InvokeAsync(value) : Task.CompletedTask;

        private Task HandleVectorWeightInput(ChangeEventArgs e) =>
            double.TryParse(e.Value?.ToString(), out var value) ? VectorWeightChanged.InvokeAsync(value) : Task.CompletedTask;

        private Task HandleKeywordWeightInput(ChangeEventArgs e) =>
            double.TryParse(e.Value?.ToString(), out var value) ? KeywordWeightChanged.InvokeAsync(value) : Task.CompletedTask;

        private Task SetContextWindowSize(int value) => ContextWindowSizeChanged.InvokeAsync(value);
    }
}
