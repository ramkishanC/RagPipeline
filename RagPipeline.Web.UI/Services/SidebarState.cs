namespace RagPipeline.Web.UI.Services
{
    /// <summary>Scoped (per-circuit) UI state for the app shell's left sidebar.</summary>
    public class SidebarState
    {
        public bool IsCollapsed { get; private set; }
        public bool IsMobileOpen { get; private set; }

        public event Action? OnChange;

        public void ToggleCollapsed()
        {
            IsCollapsed = !IsCollapsed;
            OnChange?.Invoke();
        }

        public void ToggleMobile()
        {
            IsMobileOpen = !IsMobileOpen;
            OnChange?.Invoke();
        }

        public void CloseMobile()
        {
            if (!IsMobileOpen)
            {
                return;
            }

            IsMobileOpen = false;
            OnChange?.Invoke();
        }
    }
}
