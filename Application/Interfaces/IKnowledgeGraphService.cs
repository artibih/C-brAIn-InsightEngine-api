using Cbrain.DTOs.Graph;

namespace Cbrain.Application.Interfaces
{
    public interface IKnowledgeGraphService
    {
        Task<SearchResponseDto> SearchAsync(
            string q,
            string? label,
            int limit,
            int offset,
            CancellationToken cancellationToken = default);

        Task<NodeDto?> GetNodeAsync(string id, CancellationToken cancellationToken = default);

        Task<NodeBatchResponseDto> GetNodesBatchAsync(
            NodeBatchRequestDto request,
            CancellationToken cancellationToken = default);

        Task<SubgraphResponseDto> GetNeighborsAsync(
            string id,
            int depth,
            int limit,
            string? relTypes,
            CancellationToken cancellationToken = default);

        Task<SubgraphResponseDto> GetSubgraphAsync(
            string seeds,
            int depth,
            int limit,
            string? relTypes,
            CancellationToken cancellationToken = default);

        Task<PathResponseDto> GetPathAsync(
            string fromId,
            string toId,
            int maxDepth,
            CancellationToken cancellationToken = default);

        Task StreamPathsAsync(
            string fromId,
            string toId,
            int maxDepth,
            int limit,
            Func<string, Task> onSseFrame,
            CancellationToken cancellationToken = default);

        Task<SubgraphResponseDto> ExportAsync(
            ExportRequestDto request,
            CancellationToken cancellationToken = default);

        Task<SchemaResponseDto> GetSchemaAsync(CancellationToken cancellationToken = default);

        Task<StatsResponseDto> GetStatsAsync(CancellationToken cancellationToken = default);
    }
}
