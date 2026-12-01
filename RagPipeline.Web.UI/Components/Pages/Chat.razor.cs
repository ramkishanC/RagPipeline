namespace RagPipeline.Web.UI.Components.Pages
{
    public partial class Chat
    {
        [Parameter]
        public Guid KbId { get; set; }

        [Inject]
        private KnowledgeBaseApiClient ApiClient { get; set; } = null!;

        [Inject]
        private WorkspaceShellState ShellState { get; set; } = null!;

        private bool _isLoading = true;
        private bool _notFound;
        private string? _knowledgeBaseName;

        protected override async Task OnAuthenticatedInitializedAsync()
        {
            var result = await ApiClient.GetByIdAsync(KbId);

            if (!result.Success || result.Value is null)
            {
                _notFound = true;
                _isLoading = false;
                return;
            }

            _knowledgeBaseName = result.Value.Name;
            ShellState.SetActiveKnowledgeBase(result.Value.Id, result.Value.Name);
            _isLoading = false;
        }
    }
}
