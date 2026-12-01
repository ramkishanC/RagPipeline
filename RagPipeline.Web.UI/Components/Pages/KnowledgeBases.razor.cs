using RagPipeline.Application.DTOs.KnowledgeBases;

namespace RagPipeline.Web.UI.Components.Pages
{
    public partial class KnowledgeBases
    {
        [Inject]
        private KnowledgeBaseApiClient ApiClient { get; set; } = null!;

        [Inject]
        private WorkspaceShellState ShellState { get; set; } = null!;

        [Inject]
        private IJSRuntime JsRuntime { get; set; } = null!;

        private List<KnowledgeBaseResponse> _knowledgeBases = [];
        private bool _isLoading = true;
        private string? _loadError;
        private string _searchTerm = string.Empty;

        private bool _showCreateModal;
        private string _createName = string.Empty;
        private bool _isCreating;
        private string? _createError;

        private KnowledgeBaseResponse? _pendingDelete;
        private bool _isDeleting;
        private string? _deleteError;

        private IReadOnlyList<KnowledgeBaseResponse> FilteredKnowledgeBases =>
            string.IsNullOrWhiteSpace(_searchTerm)
                ? _knowledgeBases
                : _knowledgeBases.Where(kb => kb.Name.Contains(_searchTerm, StringComparison.OrdinalIgnoreCase)).ToList();

        protected override async Task OnAuthenticatedInitializedAsync()
        {
            ShellState.ClearActiveKnowledgeBase();
            await LoadAsync();
        }

        private async Task LoadAsync()
        {
            _isLoading = true;
            _loadError = null;

            var result = await ApiClient.GetAllAsync();

            if (result.Success)
            {
                _knowledgeBases = result.Value ?? [];
            }
            else
            {
                _loadError = result.Error ?? "Failed to load knowledge bases.";
            }

            _isLoading = false;
        }

        private void OnSearchInput(ChangeEventArgs e) => _searchTerm = e.Value?.ToString() ?? string.Empty;

        private void ClearSearch() => _searchTerm = string.Empty;

        private void OpenCreateModal()
        {
            _createName = string.Empty;
            _createError = null;
            _showCreateModal = true;
        }

        private void CloseCreateModal()
        {
            if (_isCreating)
            {
                return;
            }

            _showCreateModal = false;
        }

        private async Task HandleCreateAsync()
        {
            if (string.IsNullOrWhiteSpace(_createName))
            {
                _createError = "Knowledge base name is required.";
                return;
            }

            _isCreating = true;
            _createError = null;

            var result = await ApiClient.CreateAsync(_createName.Trim());

            if (result.Success)
            {
                _showCreateModal = false;
                await LoadAsync();
            }
            else
            {
                _createError = result.Error ?? "Failed to create knowledge base.";
            }

            _isCreating = false;
        }

        private void RequestDelete(KnowledgeBaseResponse kb)
        {
            _pendingDelete = kb;
            _deleteError = null;
        }

        private void CancelDelete()
        {
            if (_isDeleting)
            {
                return;
            }

            _pendingDelete = null;
        }

        private async Task ConfirmDeleteAsync()
        {
            if (_pendingDelete is null)
            {
                return;
            }

            _isDeleting = true;
            _deleteError = null;

            var result = await ApiClient.DeleteAsync(_pendingDelete.Id);

            if (result.Success)
            {
                _pendingDelete = null;
                await LoadAsync();
            }
            else
            {
                _deleteError = result.Error ?? "Failed to delete knowledge base.";
            }

            _isDeleting = false;
        }

        private void OpenDocuments(Guid id) => Navigation.NavigateTo($"knowledge-bases/{id}/documents");

        private void OpenChat(Guid id) => Navigation.NavigateTo($"knowledge-bases/{id}/chat");

        private async Task CopyIdAsync(Guid id)
        {
            try
            {
                await JsRuntime.InvokeVoidAsync("navigator.clipboard.writeText", id.ToString());
            }
            catch (JSException)
            {
                // Clipboard API unavailable (e.g. insecure context); ignore.
            }
        }

        private static string FormatId(Guid id)
        {
            var s = id.ToString("N");
            return $"{s[..8]}...{s[^4..]}";
        }
    }
}
