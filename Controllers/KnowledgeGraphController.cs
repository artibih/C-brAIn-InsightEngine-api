using Cbrain.Application.Interfaces;
using Cbrain.DTOs.Common;
using Cbrain.DTOs.Graph;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Cbrain.Controllers
{
    /// <summary>
    /// Authenticated proxy over the remote Knowledge Graph (Neo4j) FastAPI.
    /// All endpoints mirror /api/v1/graph/* on the Python side.
    /// </summary>
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class KnowledgeGraphController : ControllerBase
    {
        private readonly IKnowledgeGraphService _service;
        private readonly ILogger<KnowledgeGraphController> _logger;

        public KnowledgeGraphController(
            IKnowledgeGraphService service,
            ILogger<KnowledgeGraphController> logger)
        {
            _service = service;
            _logger = logger;
        }

        /// <summary>Search nodes by substring; returns up to <paramref name="limit"/> hits.</summary>
        [HttpGet("search")]
        public async Task<ActionResult<ApiResponse<SearchResponseDto>>> Search(
            [FromQuery] string q,
            [FromQuery] string? label,
            [FromQuery] int limit = 20,
            [FromQuery] int offset = 0,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(q))
            {
                return BadRequest(ApiResponse<SearchResponseDto>.Fail(
                    "Query parameter 'q' is required.",
                    new List<ApiError>
                    {
                        new() { Code = "VALIDATION_ERROR", Description = "q cannot be empty." }
                    }));
            }

            // Match the Python upstream's own bounds — limit is page size (≤100),
            // offset paginates through up to 1000 results.
            limit = Math.Clamp(limit, 1, 100);
            offset = Math.Clamp(offset, 0, 1000);

            try
            {
                var result = await _service.SearchAsync(q, label, limit, offset, cancellationToken);
                return Ok(ApiResponse<SearchResponseDto>.Ok(result));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "KG search failed (q='{Query}')", q);
                return StatusCode(500, UnexpectedError<SearchResponseDto>());
            }
        }

        /// <summary>Get a single node by id.</summary>
        [HttpGet("node")]
        public async Task<ActionResult<ApiResponse<NodeDto>>> GetNode(
            [FromQuery] string id,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(id))
                return BadRequest(ApiResponse<NodeDto>.Fail("Node id is required."));

            try
            {
                var node = await _service.GetNodeAsync(id, cancellationToken);
                if (node is null)
                {
                    return NotFound(ApiResponse<NodeDto>.Fail(
                        "Node not found.",
                        new List<ApiError>
                        {
                            new() { Code = "NOT_FOUND", Description = $"Node '{id}' does not exist." }
                        }));
                }

                return Ok(ApiResponse<NodeDto>.Ok(node));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "KG get-node failed (id='{Id}')", id);
                return StatusCode(500, UnexpectedError<NodeDto>());
            }
        }

        /// <summary>Hydrate many nodes in one round-trip.</summary>
        [HttpPost("nodes/batch")]
        public async Task<ActionResult<ApiResponse<NodeBatchResponseDto>>> GetNodesBatch(
            [FromBody] NodeBatchRequestDto request,
            CancellationToken cancellationToken = default)
        {
            if (request is null || request.Ids.Count == 0 || request.Ids.Count > 500)
            {
                return BadRequest(ApiResponse<NodeBatchResponseDto>.Fail(
                    "Invalid batch request (ids must be 1–500).",
                    new List<ApiError>
                    {
                        new() { Code = "VALIDATION_ERROR", Description = "Body.ids must contain 1 to 500 items." }
                    }));
            }

            try
            {
                var result = await _service.GetNodesBatchAsync(request, cancellationToken);
                return Ok(ApiResponse<NodeBatchResponseDto>.Ok(result));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "KG nodes/batch failed");
                return StatusCode(500, UnexpectedError<NodeBatchResponseDto>());
            }
        }

        /// <summary>Fetch a node plus its immediate neighbors (1-hop by default).</summary>
        [HttpGet("neighbors")]
        public async Task<ActionResult<ApiResponse<SubgraphResponseDto>>> GetNeighbors(
            [FromQuery] string id,
            [FromQuery] int depth = 1,
            [FromQuery] int limit = 50,
            [FromQuery(Name = "rel_types")] string? relTypes = null,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(id))
                return BadRequest(ApiResponse<SubgraphResponseDto>.Fail("Node id is required."));

            depth = Math.Clamp(depth, 1, 4);
            limit = Math.Clamp(limit, 1, 500);

            try
            {
                var result = await _service.GetNeighborsAsync(id, depth, limit, relTypes, cancellationToken);
                return Ok(ApiResponse<SubgraphResponseDto>.Ok(result));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "KG neighbors failed (id='{Id}')", id);
                return StatusCode(500, UnexpectedError<SubgraphResponseDto>());
            }
        }

        /// <summary>Return the induced subgraph across multiple seed nodes.</summary>
        [HttpGet("subgraph")]
        public async Task<ActionResult<ApiResponse<SubgraphResponseDto>>> GetSubgraph(
            [FromQuery] string seeds,
            [FromQuery] int depth = 1,
            [FromQuery] int limit = 200,
            [FromQuery(Name = "rel_types")] string? relTypes = null,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(seeds))
                return BadRequest(ApiResponse<SubgraphResponseDto>.Fail("Seeds are required."));

            depth = Math.Clamp(depth, 1, 4);
            limit = Math.Clamp(limit, 1, 1000);

            try
            {
                var result = await _service.GetSubgraphAsync(seeds, depth, limit, relTypes, cancellationToken);
                return Ok(ApiResponse<SubgraphResponseDto>.Ok(result));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "KG subgraph failed (seeds='{Seeds}')", seeds);
                return StatusCode(500, UnexpectedError<SubgraphResponseDto>());
            }
        }

        /// <summary>Return a single shortest path between two nodes (if any).</summary>
        [HttpGet("paths")]
        public async Task<ActionResult<ApiResponse<PathResponseDto>>> GetPath(
            [FromQuery(Name = "from_id")] string fromId,
            [FromQuery(Name = "to_id")] string toId,
            [FromQuery(Name = "max_depth")] int maxDepth = 4,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(fromId) || string.IsNullOrWhiteSpace(toId))
                return BadRequest(ApiResponse<PathResponseDto>.Fail("from_id and to_id are required."));

            maxDepth = Math.Clamp(maxDepth, 1, 6);

            try
            {
                var result = await _service.GetPathAsync(fromId, toId, maxDepth, cancellationToken);
                return Ok(ApiResponse<PathResponseDto>.Ok(result));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "KG paths failed (from='{From}' to='{To}')", fromId, toId);
                return StatusCode(500, UnexpectedError<PathResponseDto>());
            }
        }

        /// <summary>Server-Sent Events stream of shortest-first paths between two nodes.</summary>
        [HttpGet("paths/stream")]
        public async Task<IActionResult> StreamPaths(
            [FromQuery(Name = "from_id")] string fromId,
            [FromQuery(Name = "to_id")] string toId,
            [FromQuery(Name = "max_depth")] int maxDepth = 4,
            [FromQuery] int limit = 20,
            CancellationToken cancellationToken = default)
        {
            Response.Headers.CacheControl = "no-cache";
            Response.Headers.Connection = "keep-alive";
            Response.ContentType = "text/event-stream";

            if (string.IsNullOrWhiteSpace(fromId) || string.IsNullOrWhiteSpace(toId))
            {
                Response.StatusCode = 400;
                await Response.WriteAsync("event: error\ndata: from_id and to_id are required.\n\n", cancellationToken);
                await Response.Body.FlushAsync(cancellationToken);
                return new EmptyResult();
            }

            maxDepth = Math.Clamp(maxDepth, 1, 6);
            limit = Math.Clamp(limit, 1, 100);

            try
            {
                await _service.StreamPathsAsync(
                    fromId, toId, maxDepth, limit,
                    async frame =>
                    {
                        cancellationToken.ThrowIfCancellationRequested();
                        await Response.WriteAsync(frame, cancellationToken);
                        await Response.Body.FlushAsync(cancellationToken);
                    },
                    cancellationToken);

                return new EmptyResult();
            }
            catch (OperationCanceledException)
            {
                return new EmptyResult();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "KG paths/stream failed (from='{From}' to='{To}')", fromId, toId);
                HttpContext.Response.StatusCode = 500;
                await Response.WriteAsync($"event: error\ndata: {ex.Message}\n\n", cancellationToken);
                await Response.Body.FlushAsync(cancellationToken);
                return new EmptyResult();
            }
        }

        /// <summary>Export exactly the listed nodes plus edges that connect them.</summary>
        [HttpPost("export")]
        public async Task<ActionResult<ApiResponse<SubgraphResponseDto>>> Export(
            [FromBody] ExportRequestDto request,
            CancellationToken cancellationToken = default)
        {
            if (request is null || request.NodeIds.Count == 0 || request.NodeIds.Count > 2000)
            {
                return BadRequest(ApiResponse<SubgraphResponseDto>.Fail(
                    "Invalid export request (node_ids must be 1–2000).",
                    new List<ApiError>
                    {
                        new() { Code = "VALIDATION_ERROR", Description = "Body.node_ids must contain 1 to 2000 items." }
                    }));
            }

            try
            {
                var result = await _service.ExportAsync(request, cancellationToken);
                return Ok(ApiResponse<SubgraphResponseDto>.Ok(result));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "KG export failed");
                return StatusCode(500, UnexpectedError<SubgraphResponseDto>());
            }
        }

        /// <summary>Return graph ontology metadata (labels, relationship types, display fields).</summary>
        [HttpGet("schema")]
        public async Task<ActionResult<ApiResponse<SchemaResponseDto>>> GetSchema(
            CancellationToken cancellationToken = default)
        {
            try
            {
                var schema = await _service.GetSchemaAsync(cancellationToken);
                return Ok(ApiResponse<SchemaResponseDto>.Ok(schema));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "KG schema failed");
                return StatusCode(500, UnexpectedError<SchemaResponseDto>());
            }
        }

        /// <summary>Return dashboard counts (totals + per-label, per-type).</summary>
        [HttpGet("stats")]
        public async Task<ActionResult<ApiResponse<StatsResponseDto>>> GetStats(
            CancellationToken cancellationToken = default)
        {
            try
            {
                var stats = await _service.GetStatsAsync(cancellationToken);
                return Ok(ApiResponse<StatsResponseDto>.Ok(stats));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "KG stats failed");
                return StatusCode(500, UnexpectedError<StatsResponseDto>());
            }
        }

        private static ApiResponse<T> UnexpectedError<T>() =>
            ApiResponse<T>.Fail(
                "Unexpected error.",
                new List<ApiError>
                {
                    new() { Code = "UNEXPECTED_ERROR", Description = "An unexpected error occurred while calling the knowledge graph service." }
                });
    }
}
