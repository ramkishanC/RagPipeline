using System.Text;
using RagPipeline.Application.DTOs.Search;

namespace RagPipeline.Web.UI.Models
{
    /// <summary>A message bubble in the thread. Wraps the persisted shape (role/content/sources) plus
    /// the client-only state needed while a response is actively streaming in.</summary>
    public class UiChatMessage
    {
        public Guid? Id { get; set; }

        public required string Role { get; set; }

        private readonly StringBuilder _content = new();

        public string Content => _content.ToString();

        public void AppendContent(string text) => _content.Append(text);

        public void SetContent(string text)
        {
            _content.Clear();
            _content.Append(text);
        }

        /// <summary>Only populated for messages produced by the live stream this session — not
        /// persisted, so reloaded history never has this.</summary>
        public string? RewrittenQuery { get; set; }

        public List<AskSource> Sources { get; set; } = [];

        /// <summary>Null = unknown (e.g. reloaded history, where this isn't persisted); otherwise
        /// reflects whether every [N] citation in the answer pointed at a real retrieved source.</summary>
        public bool? CitationsValid { get; set; }

        public bool IsStreaming { get; set; }

        /// <summary>Set when the stream request itself failed (rate limit, forbidden, bad request)
        /// before any answer text came back. Renders an inline error + Retry instead of bubble content.</summary>
        public string? ErrorMessage { get; set; }

        /// <summary>The query that triggered this assistant message, kept so Retry can resend it.</summary>
        public string? SourceQuery { get; set; }

        public bool? FeedbackIsHelpful { get; set; }

        public bool ShowFeedbackCommentBox { get; set; }

        public string FeedbackComment { get; set; } = string.Empty;

        public bool IsSubmittingFeedback { get; set; }

        public bool CopyConfirmed { get; set; }

        public bool IsNoContextAnswer =>
            Content.Trim().Equals(
                "I don't have enough information in the provided documents to answer this question.",
                StringComparison.OrdinalIgnoreCase);
    }
}
