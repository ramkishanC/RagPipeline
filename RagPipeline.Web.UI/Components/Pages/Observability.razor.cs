using RagPipeline.Application.DTOs.Admin;
using RagPipeline.Application.DTOs.KnowledgeBases;

namespace RagPipeline.Web.UI.Components.Pages
{
    public partial class Observability
    {
        private enum TimeRange
        {
            TwentyFourHours,
            SevenDays,
            ThirtyDays
        }

        [Inject]
        private KnowledgeBaseApiClient KnowledgeBaseApiClient { get; set; } = null!;

        [Inject]
        private ObservabilityApiClient ObservabilityApiClient { get; set; } = null!;

        [Inject]
        private WorkspaceShellState ShellState { get; set; } = null!;

        [Inject]
        private IJSRuntime JsRuntime { get; set; } = null!;

        private bool _isLoading = true;
        private bool _isRefreshing;
        private string? _loadError;

        private List<KnowledgeBaseResponse> _knowledgeBases = [];
        private Guid? _selectedKbId;
        private TimeRange _selectedRange = TimeRange.SevenDays;

        private AdminDashboardResponse? _dashboard;
        private List<QueryTelemetryResponse> _queries = [];
        private Guid? _expandedRowId;

        private string SelectedKbName => _knowledgeBases.FirstOrDefault(k => k.Id == _selectedKbId)?.Name ?? "Select a knowledge base";

        protected override async Task OnAuthenticatedInitializedAsync()
        {
            var kbResult = await KnowledgeBaseApiClient.GetAllAsync();

            if (!kbResult.Success)
            {
                _loadError = kbResult.Error ?? "Failed to load knowledge bases.";
                _isLoading = false;
                return;
            }

            _knowledgeBases = kbResult.Value ?? [];

            if (_knowledgeBases.Count == 0)
            {
                _isLoading = false;
                return;
            }

            _selectedKbId = ShellState.ActiveKnowledgeBaseId is { } activeId && _knowledgeBases.Any(k => k.Id == activeId)
                ? activeId
                : _knowledgeBases[0].Id;

            await LoadDataAsync();
            _isLoading = false;
        }

        private async Task LoadDataAsync()
        {
            if (_selectedKbId is not { } kbId)
            {
                return;
            }

            var since = RangeToSince(_selectedRange);

            var dashboardTask = ObservabilityApiClient.GetDashboardAsync(kbId, since);
            var queriesTask = ObservabilityApiClient.GetRecentQueriesAsync(kbId, since);
            await Task.WhenAll(dashboardTask, queriesTask);

            var dashboardResult = await dashboardTask;
            var queriesResult = await queriesTask;

            if (!dashboardResult.Success)
            {
                _loadError = dashboardResult.Error ?? "Failed to load dashboard metrics.";
                return;
            }

            if (!queriesResult.Success)
            {
                _loadError = queriesResult.Error ?? "Failed to load query audit log.";
                return;
            }

            _loadError = null;
            _dashboard = dashboardResult.Value;
            _queries = queriesResult.Value ?? [];
        }

        private static DateTime RangeToSince(TimeRange range) => range switch
        {
            TimeRange.TwentyFourHours => DateTime.UtcNow.AddHours(-24),
            TimeRange.SevenDays => DateTime.UtcNow.AddDays(-7),
            TimeRange.ThirtyDays => DateTime.UtcNow.AddDays(-30),
            _ => DateTime.UtcNow.AddDays(-7)
        };

        private async Task OnKnowledgeBaseChanged(ChangeEventArgs e)
        {
            if (Guid.TryParse(e.Value?.ToString(), out var id))
            {
                _selectedKbId = id;
                _expandedRowId = null;
                await LoadDataAsync();
            }
        }

        private async Task SetRangeAsync(TimeRange range)
        {
            if (_selectedRange == range)
            {
                return;
            }

            _selectedRange = range;
            await LoadDataAsync();
        }

        private async Task RefreshAsync()
        {
            _isRefreshing = true;
            await LoadDataAsync();
            _isRefreshing = false;
        }

        private void ToggleRow(Guid id) => _expandedRowId = _expandedRowId == id ? null : id;

        private async Task CopyAsync(string? text)
        {
            if (string.IsNullOrEmpty(text))
            {
                return;
            }

            try
            {
                await JsRuntime.InvokeVoidAsync("navigator.clipboard.writeText", text);
            }
            catch (JSException)
            {
                // Clipboard API unavailable (e.g. insecure context); ignore.
            }
        }

        // ---- Formatting ----

        private static string FormatSeconds(double ms) => $"{ms / 1000.0:0.00}s";

        private static string FormatMs(double ms) => $"{ms:#,##0} ms";

        private static string FormatPercent(double rate) => $"{rate * 100:0.0}%";

        private static string RelativeTime(DateTime utc)
        {
            var delta = DateTime.UtcNow - utc;

            if (delta.TotalSeconds < 60) return "just now";
            if (delta.TotalMinutes < 60) return $"{(int)delta.TotalMinutes}m ago";
            if (delta.TotalHours < 24) return $"{(int)delta.TotalHours}h ago";
            return $"{(int)delta.TotalDays}d ago";
        }

        private static (string Label, string CssClass) StatusPill(QueryTelemetryResponse q)
        {
            if (q.IsNoAnswer) return ("No Answer", "obs-status--amber");
            if (!q.CitationsValid) return ("Unverified", "obs-status--rose");
            return ("Valid", "obs-status--emerald");
        }

        private static double LatencySegmentPercent(double stageMs, double totalMs) =>
            totalMs > 0 ? Math.Clamp(stageMs / totalMs * 100.0, 0, 100) : 0;
    }
}
