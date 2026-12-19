namespace RagPipeline.Web.UI.Services
{
    /// <summary>Scoped (per-circuit) state for the currently-open knowledge base, shared by the
    /// sidebar's contextual "Active Domain" section and the header's breadcrumb.</summary>
    public class WorkspaceShellState
    {
        public Guid? ActiveKnowledgeBaseId { get; private set; }
        public string? ActiveKnowledgeBaseName { get; private set; }
        public bool IsEngineBusy { get; private set; }

        public event Action? OnChange;

        public void SetActiveKnowledgeBase(Guid id, string name)
        {
            if (ActiveKnowledgeBaseId == id && ActiveKnowledgeBaseName == name)
            {
                return;
            }

            ActiveKnowledgeBaseId = id;
            ActiveKnowledgeBaseName = name;
            OnChange?.Invoke();
        }

        public void ClearActiveKnowledgeBase()
        {
            if (ActiveKnowledgeBaseId is null)
            {
                return;
            }

            ActiveKnowledgeBaseId = null;
            ActiveKnowledgeBaseName = null;
            OnChange?.Invoke();
        }

        /// <summary>Flips the sidebar's BrandMark into its accelerated "processing" animation while
        /// documents are ingesting (or, later, while a chat response is streaming).</summary>
        public void SetEngineBusy(bool isBusy)
        {
            if (IsEngineBusy == isBusy)
            {
                return;
            }

            IsEngineBusy = isBusy;
            OnChange?.Invoke();
        }
    }
}
