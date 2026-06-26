using Cbrain.Application.Interfaces;
using Cbrain.DTOs.Graph;
using Cbrain.Infrastructure.External.Python;

namespace Cbrain.Application.Services
{
    /// <summary>
    /// Thin orchestration layer over <see cref="KnowledgeGraphClient"/>.
    /// Exists so controllers depend on an interface (testable) rather than a concrete HTTP client.
    /// </summary>
    public class KnowledgeGraphService : IKnowledgeGraphService
    {
        private readonly KnowledgeGraphClient _client;
        private readonly ILogger<KnowledgeGraphService> _logger;

        public KnowledgeGraphService(
            KnowledgeGraphClient client,
            ILogger<KnowledgeGraphService> logger)
        {
            _client = client;
            _logger = logger;
        }

        public Task<SearchResponseDto> SearchAsync(
            string q, string? label, int limit, int offset, CancellationToken cancellationToken = default)
        {
            _logger.LogInformation(
                "KG search q='{Query}' label='{Label}' limit={Limit} offset={Offset}",
                q, label, limit, offset);
            return _client.SearchAsync(q, label, limit, offset, cancellationToken);
        }

        public Task<NodeDto?> GetNodeAsync(string id, CancellationToken cancellationToken = default)
        {
            _logger.LogInformation("KG get-node id='{Id}'", id);
            return _client.GetNodeAsync(id, cancellationToken);
        }

        public Task<NodeBatchResponseDto> GetNodesBatchAsync(
            NodeBatchRequestDto request, CancellationToken cancellationToken = default)
        {
            _logger.LogInformation("KG get-nodes-batch count={Count}", request.Ids.Count);
            return _client.GetNodesBatchAsync(request, cancellationToken);
        }

        public Task<SubgraphResponseDto> GetNeighborsAsync(
            string id, int depth, int limit, string? relTypes, CancellationToken cancellationToken = default)
        {
            _logger.LogInformation(
                "KG neighbors id='{Id}' depth={Depth} limit={Limit} relTypes='{RelTypes}'",
                id, depth, limit, relTypes);
            return _client.GetNeighborsAsync(id, depth, limit, relTypes, cancellationToken);
        }

        public Task<SubgraphResponseDto> GetSubgraphAsync(
            string seeds, int depth, int limit, string? relTypes, CancellationToken cancellationToken = default)
        {
            _logger.LogInformation(
                "KG subgraph seeds='{Seeds}' depth={Depth} limit={Limit} relTypes='{RelTypes}'",
                seeds, depth, limit, relTypes);
            return _client.GetSubgraphAsync(seeds, depth, limit, relTypes, cancellationToken);
        }

        public Task<PathResponseDto> GetPathAsync(
            string fromId, string toId, int maxDepth, CancellationToken cancellationToken = default)
        {
            _logger.LogInformation("KG paths from='{From}' to='{To}' maxDepth={MaxDepth}", fromId, toId, maxDepth);
            return _client.GetPathAsync(fromId, toId, maxDepth, cancellationToken);
        }

        public Task StreamPathsAsync(
            string fromId, string toId, int maxDepth, int limit,
            Func<string, Task> onSseFrame, CancellationToken cancellationToken = default)
        {
            _logger.LogInformation(
                "KG stream-paths from='{From}' to='{To}' maxDepth={MaxDepth} limit={Limit}",
                fromId, toId, maxDepth, limit);
            return _client.StreamPathsAsync(fromId, toId, maxDepth, limit, onSseFrame, cancellationToken);
        }

        public Task<SubgraphResponseDto> ExportAsync(
            ExportRequestDto request, CancellationToken cancellationToken = default)
        {
            _logger.LogInformation("KG export count={Count}", request.NodeIds.Count);
            return _client.ExportAsync(request, cancellationToken);
        }

        public Task<SchemaResponseDto> GetSchemaAsync(CancellationToken cancellationToken = default)
            => _client.GetSchemaAsync(cancellationToken);

        public Task<StatsResponseDto> GetStatsAsync(CancellationToken cancellationToken = default)
            => _client.GetStatsAsync(cancellationToken);
    }
}
