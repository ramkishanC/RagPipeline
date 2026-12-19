namespace RagPipeline.Web.UI.Components.Layout
{
    public partial class MainLayout : IAsyncDisposable
    {
        [Inject]
        private SidebarState SidebarState { get; set; } = null!;

        [Inject]
        private WorkspaceShellState ShellState { get; set; } = null!;

        [Inject]
        private NavigationManager Navigation { get; set; } = null!;

        [Inject]
        private IHttpClientFactory HttpClientFactory { get; set; } = null!;

        private ApiStatus _apiStatus = ApiStatus.Checking;
        private CancellationTokenSource? _healthCts;

        private List<(string Label, string? Href)> Breadcrumbs => BuildBreadcrumbs();

        private (string label, string cssClass) ApiStatusDisplay => _apiStatus switch
        {
            ApiStatus.Connected => ("API Connected", "status-pill--online"),
            ApiStatus.Unreachable => ("API Unreachable", "status-pill--offline"),
            _ => ("Checking...", "status-pill--pending")
        };

        protected override void OnInitialized()
        {
            SidebarState.OnChange += StateHasChanged;
            ShellState.OnChange += StateHasChanged;
            Navigation.LocationChanged += OnLocationChanged;
        }

        protected override void OnAfterRender(bool firstRender)
        {
            if (firstRender)
            {
                _healthCts = new CancellationTokenSource();
                _ = PollHealthAsync(_healthCts.Token);
            }
        }

        private void OnLocationChanged(object? sender, LocationChangedEventArgs e) => InvokeAsync(StateHasChanged);

        private void ToggleMobileNav() => SidebarState.ToggleMobile();

        private async Task PollHealthAsync(CancellationToken cancellationToken)
        {
            try
            {
                using var timer = new PeriodicTimer(TimeSpan.FromSeconds(30));

                do
                {
                    await CheckHealthAsync(cancellationToken);
                }
                while (await timer.WaitForNextTickAsync(cancellationToken));
            }
            catch (OperationCanceledException)
            {
                // Circuit/component disposed; stop polling.
            }
        }

        private async Task CheckHealthAsync(CancellationToken cancellationToken)
        {
            try
            {
                var client = HttpClientFactory.CreateClient("RagApi");
                using var response = await client.GetAsync("health", cancellationToken);
                _apiStatus = response.IsSuccessStatusCode ? ApiStatus.Connected : ApiStatus.Unreachable;
            }
            catch (Exception) when (!cancellationToken.IsCancellationRequested)
            {
                _apiStatus = ApiStatus.Unreachable;
            }

            await InvokeAsync(StateHasChanged);
        }

        private List<(string Label, string? Href)> BuildBreadcrumbs()
        {
            var path = Navigation.ToBaseRelativePath(Navigation.Uri).Split('?')[0].Trim('/');
            var segments = path.Split('/', StringSplitOptions.RemoveEmptyEntries);

            if (segments.Length >= 2 && segments[0].Equals("admin", StringComparison.OrdinalIgnoreCase) && segments[1].Equals("observability", StringComparison.OrdinalIgnoreCase))
            {
                return [("Observability & Telemetry", null)];
            }

            var crumbs = new List<(string Label, string? Href)> { ("Knowledge Bases", "knowledge-bases") };

            if (segments.Length >= 3 && segments[0].Equals("knowledge-bases", StringComparison.OrdinalIgnoreCase))
            {
                crumbs.Add((ShellState.ActiveKnowledgeBaseName ?? "Knowledge Base", null));

                var section = segments[2].Equals("documents", StringComparison.OrdinalIgnoreCase)
                    ? "Document Studio"
                    : "Chat Workspace";
                crumbs.Add((section, null));
            }

            // The last crumb is always the current page and is never a link.
            var last = crumbs[^1];
            crumbs[^1] = (last.Label, null);

            return crumbs;
        }

        public async ValueTask DisposeAsync()
        {
            SidebarState.OnChange -= StateHasChanged;
            ShellState.OnChange -= StateHasChanged;
            Navigation.LocationChanged -= OnLocationChanged;

            if (_healthCts is not null)
            {
                await _healthCts.CancelAsync();
                _healthCts.Dispose();
            }
        }
    }
}
