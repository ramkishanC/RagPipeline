using System.Globalization;

namespace RagPipeline.Web.UI.Components.Shared
{
    public partial class BrandMark
    {
        private readonly string _idSuffix = Guid.NewGuid().ToString("N")[..8];

        private string GlowFilterId => $"rag-glow-{_idSuffix}";
        private string BloomFilterId => $"rag-bloom-{_idSuffix}";
        private string CoreGradId => $"rag-core-{_idSuffix}";
        private string PlGlowId => $"rag-pl-glow-{_idSuffix}";
        private string PlBloomId => $"rag-pl-bloom-{_idSuffix}";
        private string PlBeamGradId => $"rag-pl-beam-{_idSuffix}";

        [Parameter]
        public BrandMarkSize Size { get; set; } = BrandMarkSize.Medium;

        [Parameter]
        public bool? ShowWordmark { get; set; }

        [Parameter]
        public bool? ShowBadge { get; set; }

        [Parameter]
        public string? BadgeText { get; set; }

        /// <summary>Accelerates the signal flow and intensifies bloom/sparks (e.g. while a chat
        /// response is streaming or a document is ingesting).</summary>
        [Parameter]
        public bool IsProcessing { get; set; }

        /// <summary>Shows the full "pipeline" animation: the graph grows into two node chains around the
        /// wordmark with beams, firework bursts, swirl arcs and ambient dust. Defaults to on for Large only.</summary>
        [Parameter]
        public bool? ShowPipeline { get; set; }

        [Parameter]
        public string? CssClass { get; set; }

        private bool EffectiveShowWordmark => ShowWordmark ?? Size != BrandMarkSize.Small;

        private bool EffectiveShowBadge => ShowBadge ?? Size != BrandMarkSize.Small;

        private bool EffectiveShowPipeline => ShowPipeline ?? Size == BrandMarkSize.Large;

        private string EffectiveBadgeText =>
            !string.IsNullOrWhiteSpace(BadgeText)
                ? BadgeText
                : Size == BrandMarkSize.Large
                    ? "Enterprise RAG"
                    : "RAG";

        private bool ShowSparks => Size == BrandMarkSize.Large || IsProcessing;

        private string RootCssClass
        {
            get
            {
                var classes = new List<string> { "brand-mark", $"brand-mark--{Size.ToString().ToLowerInvariant()}" };

                if (IsProcessing)
                {
                    classes.Add("is-processing");
                }

                if (EffectiveShowPipeline)
                {
                    classes.Add("has-pipeline");
                }

                if (!string.IsNullOrWhiteSpace(CssClass))
                {
                    classes.Add(CssClass);
                }

                return string.Join(' ', classes);
            }
        }

        // ───────────────────────── Pipeline overlay geometry ─────────────────────────
        // Coordinates are in ICON units (the 40×40 icon viewBox), so the overlay lines up with
        // the icon's own nodes. x grows to the right across the wordmark + badge.
        // The upper chain stays above the text (y < 4) and the lower chain below it (y > 36).

        /// <summary>Overlay viewBox: x −24…206, y −34…74 (icon units).</summary>
        private const string PipelineViewBox = "-24 -34 230 108";

        private const int BurstParticles = 18;

        private static readonly (double X, double Y)[] UpperChain =
        {
            // starts at the icon's grey dormant node, stays short (ends above the end of the wordmark)
            (32, 13), (60, -4), (98, 4), (119, -7), (138, 5),
        };

        private static readonly (double X, double Y)[] LowerChain =
        {
            // starts at the icon's bottom node, longer, runs under the badge with a flat final run
            (20, 34), (53, 49), (95, 40), (118, 50), (136, 42), (169, 42),
        };

        private static readonly string UpperPath = ToPath(UpperChain);
        private static readonly string LowerPath = ToPath(LowerChain);

        /// <summary>Smooth sine-like pulse riding over the right end of the lower chain.</summary>
        private const string WavePath = "M138 43 C146 64 162 66 168 44 C172 36 186 38 198 36";

        private sealed record Swirl(string Path, double T);

        private static readonly Swirl[] Swirls =
        {
            new("M104 -14 C116 -28 138 -24 140 -10", 0.40),
            new("M100 60 C112 72 132 70 136 58", 0.52),
            new("M30 58 C38 70 56 68 60 58", 0.58),
        };

        /// <summary>T = fraction of the cycle at which the burst fires. Tone picks the colour.</summary>
        private sealed record Burst(double X, double Y, double T, string Tone);

        private static readonly Burst[] Bursts =
        {
            new(8, 13, 0.14, "violet"),    // icon hubs
            new(20, 34, 0.17, "violet"),
            new(60, -4, 0.26, "cyan"),
            new(98, 4, 0.32, "violet"),
            new(119, -7, 0.38, "cyan"),
            new(53, 49, 0.40, "cyan"),
            new(138, 5, 0.44, "violet"),
            new(95, 40, 0.48, "violet"),
            new(118, 50, 0.54, "cyan"),
            new(136, 42, 0.60, "violet"),
            new(169, 42, 0.66, "cyan"),
        };

        private sealed record Mote(double X, double Y, double R, double T, bool Warm);

        private static readonly Mote[] Dust = BuildDust();

        private static Mote[] BuildDust()
        {
            var rnd = new Random(42); // fixed seed → identical layout every render
            var motes = new Mote[36];
            for (var i = 0; i < motes.Length; i++)
            {
                motes[i] = new Mote(
                    X: -20 + rnd.NextDouble() * 224,
                    Y: -30 + rnd.NextDouble() * 100,
                    R: 0.45 + rnd.NextDouble() * 0.85,
                    T: 0.50 + rnd.NextDouble() * 0.42,
                    Warm: rnd.NextDouble() < 0.55);
            }

            return motes;
        }

        private static string ToPath((double X, double Y)[] points) =>
            "M" + string.Join(" L", points.Select(p => $"{F(p.X)} {F(p.Y)}"));

        private static string F(double value) => value.ToString("0.##", CultureInfo.InvariantCulture);
    }
}
