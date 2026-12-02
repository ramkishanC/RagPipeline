using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using RagPipeline.Application.DTOs;
using RagPipeline.Application.DTOs.Admin;
using RagPipeline.Application.DTOs.Search;
using RagPipeline.Application.Interfaces.Services;
using System.Diagnostics;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace RagPipeline.API.Controllers
{
    [Authorize]
    [EnableRateLimiting("rag-standard")]
    [ApiController]
    [Route("api/[controller]")]
    public class SearchController : ControllerBase
    {
        private readonly IVectorSearchService _vectorSearchService;
        private readonly IKeywordSearchService _keywordSearchService;
        private readonly IHybridSearchService _hybridSearchService;
        private readonly IRerankedSearchService _rerankedSearchService;
        private readonly IAnswerGenerationService _answerGenerationService;
        private readonly IKnowledgeBaseService _knowledgeBaseService;
        private readonly ICurrentUserService _currentUserService;
        private readonly IConversationService _conversationService;
        private readonly IQueryRewritingService _queryRewritingService;
        private readonly IContextExpansionService _contextExpansionService;
        private readonly IObservabilityService _observabilityService;

        public SearchController(IVectorSearchService vectorSearchService, IKeywordSearchService keywordSearchService, IHybridSearchService hybridSearchService, IRerankedSearchService rerankedSearchService, IAnswerGenerationService answerGenerationService, IKnowledgeBaseService knowledgeBaseService, ICurrentUserService currentUserService, IConversationService conversationService, IQueryRewritingService queryRewritingService, IContextExpansionService contextExpansionService, IObservabilityService observabilityService)
        {
            _vectorSearchService = vectorSearchService;
            _keywordSearchService = keywordSearchService;
            _hybridSearchService = hybridSearchService;
            _rerankedSearchService = rerankedSearchService;
            _answerGenerationService = answerGenerationService;
            _knowledgeBaseService = knowledgeBaseService;
            _currentUserService = currentUserService;
            _conversationService = conversationService;
            _queryRewritingService = queryRewritingService;
            _contextExpansionService = contextExpansionService;
            _observabilityService = observabilityService;
        }

        /// <summary>Searches vectors within a knowledge base owned by the current user.</summary>
        /// <param name="request">The knowledge base, query, and result limit.</param>
        /// <param name="cancellationToken">The request cancellation token.</param>
        [HttpPost("vector")]
        [ProducesResponseType(typeof(VectorSearchResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(string), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status403Forbidden)]
        public async Task<ActionResult<VectorSearchResponse>> VectorSearch(VectorSearchRequest request, CancellationToken cancellationToken)
        {
            var externalUserId = _currentUserService.GetUserId();

            if (string.IsNullOrWhiteSpace(externalUserId))
            {
                return BadRequest("X-User-Id header is required.");
            }

            if (request.KnowledgeBaseId == Guid.Empty)
            {
                return BadRequest("KnowledgeBaseId is required.");
            }

            if (!await HasKnowledgeBaseAccessAsync(request.KnowledgeBaseId, externalUserId, cancellationToken))
            {
                return ForbiddenKnowledgeBase();
            }

            var result = await _vectorSearchService.SearchAsync(request.KnowledgeBaseId, request.Query, request.TopK, request.Category, request.Tags, cancellationToken);
            return Ok(result);
        }

        /// <summary>Searches document text within a knowledge base owned by the current user.</summary>
        /// <param name="request">The knowledge base, query, and result limit.</param>
        /// <param name="cancellationToken">The request cancellation token.</param>
        [HttpPost("keyword")]
        [ProducesResponseType(typeof(KeywordSearchResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(string), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status403Forbidden)]
        public async Task<ActionResult<KeywordSearchResponse>> KeywordSearch(KeywordSearchRequest request, CancellationToken cancellationToken)
        {
            var externalUserId = _currentUserService.GetUserId();

            if (string.IsNullOrWhiteSpace(externalUserId))
            {
                return BadRequest("X-User-Id header is required.");
            }

            if (request.KnowledgeBaseId == Guid.Empty)
            {
                return BadRequest("KnowledgeBaseId is required.");
            }

            if (!await HasKnowledgeBaseAccessAsync(request.KnowledgeBaseId, externalUserId, cancellationToken))
            {
                return ForbiddenKnowledgeBase();
            }

            var result = await _keywordSearchService.SearchAsync(request.KnowledgeBaseId, request.Query, request.TopK, request.Category, request.Tags, cancellationToken);
            return Ok(result);
        }

        /// <summary>Combines vector and keyword results for a knowledge base owned by the current user.</summary>
        /// <param name="request">The knowledge base, query, and result limit.</param>
        /// <param name="cancellationToken">The request cancellation token.</param>
        [HttpPost("hybrid")]
        [ProducesResponseType(typeof(HybridSearchResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(string), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status403Forbidden)]
        public async Task<ActionResult<HybridSearchResponse>> HybridSearch(HybridSearchRequest request, CancellationToken cancellationToken)
        {
            var externalUserId = _currentUserService.GetUserId();

            if (string.IsNullOrWhiteSpace(externalUserId))
            {
                return BadRequest("X-User-Id header is required.");
            }

            if (request.KnowledgeBaseId == Guid.Empty)
            {
                return BadRequest("KnowledgeBaseId is required.");
            }

            if (!await HasKnowledgeBaseAccessAsync(request.KnowledgeBaseId, externalUserId, cancellationToken))
            {
                return ForbiddenKnowledgeBase();
            }

            var result = await _hybridSearchService.SearchAsync(request.KnowledgeBaseId, request.Query, request.TopK, request.Category, request.Tags, request.VectorWeight, request.KeywordWeight, cancellationToken);
            return Ok(result);
        }

        /// <summary>Reranks hybrid results for a knowledge base owned by the current user.</summary>
        /// <param name="request">The knowledge base, query, and result limit.</param>
        /// <param name="cancellationToken">The request cancellation token.</param>
        [HttpPost("reranked")]
        [ProducesResponseType(typeof(RerankedSearchResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(string), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status403Forbidden)]
        public async Task<ActionResult<RerankedSearchResponse>> RerankedSearch(HybridSearchRequest request, CancellationToken cancellationToken)
        {
            var externalUserId = _currentUserService.GetUserId();

            if (string.IsNullOrWhiteSpace(externalUserId))
            {
                return BadRequest("X-User-Id header is required.");
            }

            if (request.KnowledgeBaseId == Guid.Empty)
            {
                return BadRequest("KnowledgeBaseId is required.");
            }

            if (!await HasKnowledgeBaseAccessAsync(request.KnowledgeBaseId, externalUserId, cancellationToken))
            {
                return ForbiddenKnowledgeBase();
            }

            var result = await _rerankedSearchService.SearchAsync(request.KnowledgeBaseId, request.Query, request.TopK, request.Category, request.Tags, request.VectorWeight, request.KeywordWeight, cancellationToken);

            return Ok(result);
        }

        /// <summary>Generates a cited answer using documents from a knowledge base owned by the current user.</summary>
        /// <param name="request">The knowledge base, question, and retrieval limit.</param>
        /// <param name="cancellationToken">The request cancellation token.</param>
        [EnableRateLimiting("rag-llm")]
        [HttpPost("ask")]
        [ProducesResponseType(typeof(AskResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(string), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status403Forbidden)]
        public async Task<ActionResult<AskResponse>> Ask(AskRequest request, CancellationToken cancellationToken)
        {
            var externalUserId = _currentUserService.GetUserId();

            if (string.IsNullOrWhiteSpace(externalUserId))
            {
                return BadRequest("X-User-Id header is required.");
            }

            if (request.KnowledgeBaseId == Guid.Empty)
            {
                return BadRequest("KnowledgeBaseId is required.");
            }

            if (string.IsNullOrWhiteSpace(request.Query))
            {
                return BadRequest("Query is required.");
            }

            if (!await HasKnowledgeBaseAccessAsync(request.KnowledgeBaseId, externalUserId, cancellationToken))
            {
                return ForbiddenKnowledgeBase();
            }

            // 1. Resolve or Create Conversation
            Guid currentConversationId;
            if (request.ConversationId.HasValue && request.ConversationId.Value != Guid.Empty)
            {
                var conversation = await _conversationService.GetByIdAsync(request.ConversationId.Value, cancellationToken);
                if (conversation == null || conversation.KnowledgeBaseId != request.KnowledgeBaseId)
                {
                    return BadRequest("Invalid ConversationId for this Knowledge Base.");
                }
                currentConversationId = conversation.Id;
            }
            else
            {
                var title = request.Query.Length > 50 ? request.Query[..50] + "..." : request.Query;
                var newConv = await _conversationService.CreateAsync(request.KnowledgeBaseId, title, cancellationToken);
                currentConversationId = newConv.Id;
            }

            // 2. Fetch history BEFORE saving the current user message (last 6 messages = 3 full turns)
            var history = await _conversationService.GetRecentMessagesAsync(currentConversationId, 6, cancellationToken);

            // 3. Save current user query to DB via Service Layer
            await _conversationService.AddMessageAsync(currentConversationId, "user", request.Query, null, cancellationToken);

            var totalSw = Stopwatch.StartNew();

            // 4. Rewrite query into a standalone search query using conversation history
            var rewriteSw = Stopwatch.StartNew();
            var standaloneQuery = await _queryRewritingService.RewriteQueryAsync(request.Query, history, cancellationToken);
            rewriteSw.Stop();

            // 5. Execute RAG Retrieval using the standalone rewritten query
            var retrievalSw = Stopwatch.StartNew();
            var rerankedResult = await _rerankedSearchService.SearchAsync(request.KnowledgeBaseId, standaloneQuery, request.TopK, request.Category, request.Tags, request.VectorWeight, request.KeywordWeight, cancellationToken);

            // Rerank score orders candidates but is no longer a hard accept/reject floor here: the
            // reranker's absolute scores are poorly calibrated for some query shapes (e.g. short
            // factual/named-entity questions against structured headers) and were rejecting genuinely
            // relevant retrievals. The LLM's own prompt-level abstention ("If the context does not
            // contain enough information...") is the real no-answer guardrail now.
            var relevantResults = rerankedResult.Results;

            // 6. Handle "No Context Found" Gracefully (only when retrieval itself found nothing)
            if (relevantResults.Count == 0)
            {
                retrievalSw.Stop();
                totalSw.Stop();
                var noContextAnswer = "I don't have enough information in the provided documents to answer this question.";

                // Save AI fallback response via Service Layer
                var noContextMsgId = await _conversationService.AddMessageAsync(currentConversationId, "assistant", noContextAnswer, null, cancellationToken);
                await _observabilityService.RecordQueryTelemetryAsync(new RecordQueryTelemetryRequest { KnowledgeBaseId = request.KnowledgeBaseId, ConversationId = currentConversationId, ChatMessageId = noContextMsgId, Query = request.Query, RewrittenQuery = standaloneQuery, RewriteLatencyMs = rewriteSw.ElapsedMilliseconds, RetrievalLatencyMs = retrievalSw.ElapsedMilliseconds, LlmLatencyMs = 0, TotalLatencyMs = totalSw.ElapsedMilliseconds, RetrievedChunkCount = 0, PromptText = request.Query, CompletionText = noContextAnswer, IsNoAnswer = true, CitationsValid = true }, cancellationToken);

                return Ok(new AskResponse
                {
                    ConversationId = currentConversationId,
                    MessageId = noContextMsgId,
                    Query = request.Query,
                    RewrittenQuery = standaloneQuery,
                    Answer = noContextAnswer,
                    Sources = []
                });
            }

            // 7. Format Sources & Context
            var sources = relevantResults
                .Select((x, index) => new AskSource
                {
                    Citation = $"[{index + 1}]",
                    DocumentId = x.DocumentId,
                    FileName = x.FileName,
                    ChunkId = x.ChunkId,
                    ChunkIndex = x.ChunkIndex,
                    RerankScore = x.RerankScore,
                    Content = x.Content
                })
                .ToList();

            var context = await _contextExpansionService.BuildExpandedContextAsync(relevantResults, request.ContextWindowSize, cancellationToken);
            retrievalSw.Stop();

            // 8. Generate Answer via Ollama (passing history)
            var llmSw = Stopwatch.StartNew();
            var answer = await _answerGenerationService.GenerateAnswerAsync(request.Query, context, history, cancellationToken);
            llmSw.Stop();
            totalSw.Stop();
            var citationsValid = HasValidCitations(answer, sources.Count);
            var isLlmAbstention = answer.Trim().Equals("The information is not available in the provided context.", StringComparison.OrdinalIgnoreCase);

            // 9. Validate & Mark Cited Sources, then save first so telemetry can reference the message it describes.
            string responseAnswer;
            if (!citationsValid)
            {
                responseAnswer = "I could not verify the generated answer against the retrieved sources.";
            }
            else
            {
                MarkCitedSources(answer, sources);
                responseAnswer = answer;
            }

            var assistantMessageId = await _conversationService.AddMessageAsync(currentConversationId, "assistant", responseAnswer, JsonSerializer.Serialize(sources), cancellationToken);

            await _observabilityService.RecordQueryTelemetryAsync(new RecordQueryTelemetryRequest { KnowledgeBaseId = request.KnowledgeBaseId, ConversationId = currentConversationId, ChatMessageId = assistantMessageId, Query = request.Query, RewrittenQuery = standaloneQuery, RewriteLatencyMs = rewriteSw.ElapsedMilliseconds, RetrievalLatencyMs = retrievalSw.ElapsedMilliseconds, LlmLatencyMs = llmSw.ElapsedMilliseconds, TotalLatencyMs = totalSw.ElapsedMilliseconds, RetrievedChunkCount = relevantResults.Count, PromptText = string.Join("\n", context) + "\n" + request.Query, CompletionText = answer, IsNoAnswer = isLlmAbstention, CitationsValid = citationsValid, IsSuccess = citationsValid, ErrorMessage = citationsValid ? null : "Generated answer citations could not be verified." }, cancellationToken);

            return Ok(new AskResponse
            {
                ConversationId = currentConversationId,
                MessageId = assistantMessageId,
                Query = request.Query,
                RewrittenQuery = standaloneQuery,
                Answer = responseAnswer,
                Sources = sources
            });
        }

        /// <summary>Streams a cited answer using Server-Sent Events (SSE).</summary>
        [EnableRateLimiting("rag-llm")]
        [HttpPost("ask/stream")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(string), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status403Forbidden)]
        public async Task AskStream(AskRequest request, CancellationToken cancellationToken)
        {
            var externalUserId = _currentUserService.GetUserId();
            if (string.IsNullOrWhiteSpace(externalUserId))
            {
                Response.StatusCode = 400;
                await Response.WriteAsync("X-User-Id header is required.");
                return;
            }

            if (request.KnowledgeBaseId == Guid.Empty)
            {
                Response.StatusCode = 400;
                await Response.WriteAsync("KnowledgeBaseId is required.", cancellationToken);
                return;
            }

            if (string.IsNullOrWhiteSpace(request.Query))
            {
                Response.StatusCode = 400;
                await Response.WriteAsync("Query is required.", cancellationToken);
                return;
            }

            if (!await HasKnowledgeBaseAccessAsync(request.KnowledgeBaseId, externalUserId, cancellationToken))
            {
                Response.StatusCode = 403;
                await Response.WriteAsJsonAsync(new ApiErrorResponse { Message = "You do not have access to this knowledge base." }, cancellationToken);
                return;
            }

            // 1. Resolve/Create Conversation BEFORE starting SSE stream so invalid IDs return 400
            Guid currentConversationId;
            if (request.ConversationId.HasValue && request.ConversationId.Value != Guid.Empty)
            {
                var conversation = await _conversationService.GetByIdAsync(request.ConversationId.Value, cancellationToken);
                if (conversation == null || conversation.KnowledgeBaseId != request.KnowledgeBaseId)
                {
                    Response.StatusCode = 400;
                    await Response.WriteAsync("Invalid ConversationId for this Knowledge Base.", cancellationToken);
                    return;
                }
                currentConversationId = conversation.Id;
            }
            else
            {
                var title = request.Query.Length > 50 ? request.Query[..50] + "..." : request.Query;
                var newConv = await _conversationService.CreateAsync(request.KnowledgeBaseId, title, cancellationToken);
                currentConversationId = newConv.Id;
            }

            // 2. Setup SSE Headers
            Response.Headers.Append("Content-Type", "text/event-stream");
            Response.Headers.Append("Cache-Control", "no-cache");
            Response.Headers.Append("Connection", "keep-alive");

            // 3. History, User Message Saving & Query Rewriting
            var history = await _conversationService.GetRecentMessagesAsync(currentConversationId, 6, cancellationToken);
            await _conversationService.AddMessageAsync(currentConversationId, "user", request.Query, null, cancellationToken);
            var totalSw = Stopwatch.StartNew();
            var rewriteSw = Stopwatch.StartNew();
            var standaloneQuery = await _queryRewritingService.RewriteQueryAsync(request.Query, history, cancellationToken);
            rewriteSw.Stop();

            // Send initial metadata payload (including the rewritten query)
            var metaPayload = JsonSerializer.Serialize(new
            {
                type = "meta",
                conversationId = currentConversationId,
                rewrittenQuery = standaloneQuery
            });
            await Response.WriteAsync($"data: {metaPayload}\n\n", cancellationToken);
            await Response.Body.FlushAsync(cancellationToken);

            // 4. RAG Retrieval using the standalone rewritten query
            var retrievalSw = Stopwatch.StartNew();
            var rerankedResult = await _rerankedSearchService.SearchAsync(request.KnowledgeBaseId, standaloneQuery, request.TopK, request.Category, request.Tags, request.VectorWeight, request.KeywordWeight, cancellationToken);

            // See the comment in Ask() above: rerank score orders candidates but is no longer a hard
            // accept/reject floor — only an empty retrieval itself triggers the no-context fallback.
            var relevantResults = rerankedResult.Results;

            if (relevantResults.Count == 0)
            {
                retrievalSw.Stop();
                totalSw.Stop();
                var noContextAnswer = "I don't have enough information in the provided documents to answer this question.";
                var noContextMessageId = await _conversationService.AddMessageAsync(currentConversationId, "assistant", noContextAnswer, null, cancellationToken);
                await _observabilityService.RecordQueryTelemetryAsync(new RecordQueryTelemetryRequest { KnowledgeBaseId = request.KnowledgeBaseId, ConversationId = currentConversationId, ChatMessageId = noContextMessageId, Query = request.Query, RewrittenQuery = standaloneQuery, RewriteLatencyMs = rewriteSw.ElapsedMilliseconds, RetrievalLatencyMs = retrievalSw.ElapsedMilliseconds, LlmLatencyMs = 0, TotalLatencyMs = totalSw.ElapsedMilliseconds, RetrievedChunkCount = 0, PromptText = request.Query, CompletionText = noContextAnswer, IsNoAnswer = true, CitationsValid = true }, cancellationToken);

                var payload = JsonSerializer.Serialize(new { type = "chunk", messageId = noContextMessageId, text = noContextAnswer });
                await Response.WriteAsync($"data: {payload}\n\n", cancellationToken);
                await Response.WriteAsync("data: [DONE]\n\n", cancellationToken);
                await Response.Body.FlushAsync(cancellationToken);
                return;
            }

            // 5. Context Prep
            var sources = relevantResults.Select((x, index) => new AskSource
            {
                Citation = $"[{index + 1}]",
                DocumentId = x.DocumentId,
                FileName = x.FileName,
                ChunkId = x.ChunkId,
                ChunkIndex = x.ChunkIndex,
                RerankScore = x.RerankScore,
                Content = x.Content
            }).ToList();

            var context = await _contextExpansionService.BuildExpandedContextAsync(relevantResults, request.ContextWindowSize, cancellationToken);
            retrievalSw.Stop();

            // 6. Execute Streaming
            var llmSw = Stopwatch.StartNew();
            var stream = _answerGenerationService.GenerateStreamedAnswerAsync(request.Query, context, history, cancellationToken);
            var fullAnswer = new StringBuilder();

            await foreach (var chunk in stream)
            {
                fullAnswer.Append(chunk);

                var chunkPayload = JsonSerializer.Serialize(new { type = "chunk", text = chunk });
                await Response.WriteAsync($"data: {chunkPayload}\n\n", cancellationToken);
                await Response.Body.FlushAsync(cancellationToken);
            }
            llmSw.Stop();
            totalSw.Stop();

            // 7. Mark Cited Sources, Emit Sources Event & Save Assistant Message to DB
            var finalAnswerString = fullAnswer.ToString();
            var citationsValid = HasValidCitations(finalAnswerString, sources.Count);
            var isLlmAbstention = finalAnswerString.Trim().Equals("The information is not available in the provided context.", StringComparison.OrdinalIgnoreCase);
            MarkCitedSources(finalAnswerString, sources);

            var assistantMessageId = await _conversationService.AddMessageAsync(currentConversationId, "assistant", finalAnswerString, JsonSerializer.Serialize(sources), cancellationToken);

            await _observabilityService.RecordQueryTelemetryAsync(new RecordQueryTelemetryRequest { KnowledgeBaseId = request.KnowledgeBaseId, ConversationId = currentConversationId, ChatMessageId = assistantMessageId, Query = request.Query, RewrittenQuery = standaloneQuery, RewriteLatencyMs = rewriteSw.ElapsedMilliseconds, RetrievalLatencyMs = retrievalSw.ElapsedMilliseconds, LlmLatencyMs = llmSw.ElapsedMilliseconds, TotalLatencyMs = totalSw.ElapsedMilliseconds, RetrievedChunkCount = relevantResults.Count, PromptText = string.Join("\n", context) + "\n" + request.Query, CompletionText = finalAnswerString, IsNoAnswer = isLlmAbstention, CitationsValid = citationsValid, IsSuccess = citationsValid, ErrorMessage = citationsValid ? null : "Generated answer citations could not be verified." }, cancellationToken);

            var sourcesPayload = JsonSerializer.Serialize(new
            {
                type = "sources",
                messageId = assistantMessageId,
                citationsValid = citationsValid,
                sources = sources
            });
            await Response.WriteAsync($"data: {sourcesPayload}\n\n", cancellationToken);
            await Response.Body.FlushAsync(cancellationToken);

            // Signal stream completion
            await Response.WriteAsync("data: [DONE]\n\n", cancellationToken);
            await Response.Body.FlushAsync(cancellationToken);
        }


        private static void MarkCitedSources(string answer, List<AskSource> sources)
        {
            var citedIndices = Regex.Matches(answer, @"\[(\d+)\]")
                .Select(m => int.TryParse(m.Groups[1].Value, out var n) ? n : -1)
                .Where(n => n >= 1 && n <= sources.Count)
                .ToHashSet();

            for (var i = 0; i < sources.Count; i++)
            {
                sources[i].IsCited = citedIndices.Contains(i + 1);
            }
        }

        private static bool HasValidCitations(string answer, int sourceCount)
        {
            if (sourceCount <= 0)
            {
                return true;
            }

            if (answer.Trim().Equals("The information is not available in the provided context.", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            var matches = Regex.Matches(answer, @"\[(\d+)\]");

            if (matches.Count == 0)
            {
                return false;
            }

            foreach (Match match in matches)
            {
                if (!int.TryParse(match.Groups[1].Value, out var citationNumber))
                {
                    return false;
                }

                if (citationNumber < 1 || citationNumber > sourceCount)
                {
                    return false;
                }
            }

            return true;
        }

        private async Task<bool> HasKnowledgeBaseAccessAsync(Guid knowledgeBaseId, string externalUserId, CancellationToken cancellationToken)
        {
            return await _knowledgeBaseService.HasAccessAsync(knowledgeBaseId, externalUserId, cancellationToken);
        }

        private ObjectResult ForbiddenKnowledgeBase()
        {
            return StatusCode(StatusCodes.Status403Forbidden, new ApiErrorResponse { Message = "You do not have access to this knowledge base." });
        }
    }
}
