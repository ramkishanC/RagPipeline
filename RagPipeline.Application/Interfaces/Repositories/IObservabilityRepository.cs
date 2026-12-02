using RagPipeline.Application.DTOs.Admin;
using RagPipeline.Domain.Entities;

namespace RagPipeline.Application.Interfaces.Repositories
{
    public interface IObservabilityRepository
    {
        Task AddTelemetryAsync(RagQueryTelemetry telemetry, CancellationToken cancellationToken = default);
        Task<AdminDashboardResponse> GetDashboardMetricsAsync(Guid knowledgeBaseId, DateTime? since = null, CancellationToken cancellationToken = default);
        Task<List<RagQueryTelemetry>> GetRecentTelemetriesAsync(Guid knowledgeBaseId, bool? onlyNoAnswer = null, DateTime? since = null, int limit = 50, CancellationToken cancellationToken = default);
        Task<Dictionary<Guid, bool>> GetFeedbackByChatMessageIdsAsync(IEnumerable<Guid> chatMessageIds, CancellationToken cancellationToken = default);
    }
}
