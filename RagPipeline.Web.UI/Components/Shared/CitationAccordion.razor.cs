using RagPipeline.Application.DTOs.Search;

namespace RagPipeline.Web.UI.Components.Shared
{
    public partial class CitationAccordion
    {
        [Parameter]
        public List<AskSource> Sources { get; set; } = [];

        /// <summary>Null when unknown (reloaded history never persists this) — the verified/unverified
        /// badge only renders when this has a value.</summary>
        [Parameter]
        public bool? CitationsValid { get; set; }

        private bool _expanded;
        private bool _showUncited;
        private readonly HashSet<Guid> _expandedChunks = [];

        private List<AskSource> CitedSources => Sources.Where(s => s.IsCited).ToList();
        private List<AskSource> UncitedSources => Sources.Where(s => !s.IsCited).ToList();

        private void ToggleExpanded() => _expanded = !_expanded;

        private void ToggleUncited() => _showUncited = !_showUncited;

        private void ToggleChunk(Guid chunkId)
        {
            if (!_expandedChunks.Add(chunkId))
            {
                _expandedChunks.Remove(chunkId);
            }
        }

        private bool IsChunkExpanded(Guid chunkId) => _expandedChunks.Contains(chunkId);

        /// <summary>
        /// The reranker's cross-encoder scores run on a very compressed scale (an obvious, clean
        /// match scored ~0.005 in testing; a clearly irrelevant one ~0.00001) — there's no confidently
        /// calibrated absolute cutoff for "good" vs "weak" yet, so every card gets one neutral style
        /// rather than a fabricated high/low distinction. Rank order in the list (already sorted by
        /// RerankScore descending) is the honest relevance signal here, not the raw number.
        /// </summary>
        private const string ScoreCssClass = "source-card__score--indigo";

        /// <summary>P3 (3 decimal places) so distinct scores stay distinguishable at this scale —
        /// P0/P1 round everything observed so far down to "0%".</summary>
        private static string FormatScore(double rerankScore) => rerankScore.ToString("P3");
    }
}
