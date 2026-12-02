using RagPipeline.Application.DTOs.Search;

namespace RagPipeline.Web.UI.Models
{
    /// <summary>Shape of a single `data: {...}` SSE payload from POST api/search/ask/stream. Fields are
    /// nullable/optional since each event type (meta/chunk/sources) only populates a subset.</summary>
    public class SseChatEvent
    {
        public string Type { get; set; } = string.Empty;

        public Guid? ConversationId { get; set; }

        public string? RewrittenQuery { get; set; }

        public string? Text { get; set; }

        /// <summary>Present on the "sources" event always, and on a "chunk" event only in the
        /// short-circuit no-context-found case (a single chunk with no streaming).</summary>
        public Guid? MessageId { get; set; }

        public bool? CitationsValid { get; set; }

        public List<AskSource>? Sources { get; set; }
    }
}
