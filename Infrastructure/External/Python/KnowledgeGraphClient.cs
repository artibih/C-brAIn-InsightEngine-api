using Cbrain.Application.Config;
using Cbrain.DTOs.Graph;
using Microsoft.Extensions.Options;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;

namespace Cbrain.Infrastructure.External.Python
{
    /// <summary>
    /// Typed client for the remote Knowledge Graph (Neo4j) FastAPI.
    /// Base URL and optional API key come from <see cref="KnowledgeGraphApiSettings"/>.
    /// </summary>
    public class KnowledgeGraphClient
    {
        private const string BasePath = "api/v1/graph";

        private readonly HttpClient _httpClient;
        private readonly KnowledgeGraphApiSettings _settings;
        private readonly ILogger<KnowledgeGraphClient> _logger;

        public KnowledgeGraphClient(
            HttpClient httpClient,
            IOptions<KnowledgeGraphApiSettings> options,
            ILogger<KnowledgeGraphClient> logger)
        {
            _httpClient = httpClient;
            _settings = options.Value;
            _logger = logger;

            if (!string.IsNullOrWhiteSpace(_settings.BaseUrl))
            {
                _httpClient.BaseAddress = new Uri(_settings.BaseUrl);
            }

            if (!string.IsNullOrWhiteSpace(_settings.ApiKey))
            {
                _httpClient.DefaultRequestHeaders.Authorization =
                    new AuthenticationHeaderValue("Bearer", _settings.ApiKey);
            }
        }

        public async Task<SearchResponseDto> SearchAsync(
            string q,
            string? label,
            int limit,
            int offset,
            CancellationToken cancellationToken = default)
        {
            var query = $"q={Uri.EscapeDataString(q)}&limit={limit}&offset={offset}";
            if (!string.IsNullOrWhiteSpace(label))
                query += $"&label={Uri.EscapeDataString(label)}";

            var url = $"{BasePath}/search?{query}";
            return await GetAsync<SearchResponseDto>(url, cancellationToken)
                ?? new SearchResponseDto { Query = q };
        }

        public async Task<NodeDto?> GetNodeAsync(string id, CancellationToken cancellationToken = default)
        {
            var url = $"{BasePath}/node?id={Uri.EscapeDataString(id)}";
            using var request = new HttpRequestMessage(HttpMethod.Get, url);
            using var response = await _httpClient.SendAsync(request, cancellationToken);

            if (response.StatusCode == HttpStatusCode.NotFound)
                return null;

            await EnsureSuccess(response, url, cancellationToken);

            await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
            return await JsonSerializer.DeserializeAsync<NodeDto>(stream, PythonJson.Options, cancellationToken);
        }

        public async Task<NodeBatchResponseDto> GetNodesBatchAsync(
            NodeBatchRequestDto request,
            CancellationToken cancellationToken = default)
        {
            var url = $"{BasePath}/nodes/batch";
            using var httpRequest = new HttpRequestMessage(HttpMethod.Post, url)
            {
                Content = JsonContent.Create(request, options: PythonJson.Options)
            };
            using var response = await _httpClient.SendAsync(httpRequest, cancellationToken);
            await EnsureSuccess(response, url, cancellationToken);

            await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
            return await JsonSerializer.DeserializeAsync<NodeBatchResponseDto>(stream, PythonJson.Options, cancellationToken)
                   ?? new NodeBatchResponseDto();
        }

        public async Task<SubgraphResponseDto> GetNeighborsAsync(
            string id,
            int depth,
            int limit,
            string? relTypes,
            CancellationToken cancellationToken = default)
        {
            var query = $"id={Uri.EscapeDataString(id)}&depth={depth}&limit={limit}";
            if (!string.IsNullOrWhiteSpace(relTypes))
                query += $"&rel_types={Uri.EscapeDataString(relTypes)}";

            var url = $"{BasePath}/neighbors?{query}";
            return await GetAsync<SubgraphResponseDto>(url, cancellationToken)
                   ?? new SubgraphResponseDto();
        }

        public async Task<SubgraphResponseDto> GetSubgraphAsync(
            string seeds,
            int depth,
            int limit,
            string? relTypes,
            CancellationToken cancellationToken = default)
        {
            var query = $"seeds={Uri.EscapeDataString(seeds)}&depth={depth}&limit={limit}";
            if (!string.IsNullOrWhiteSpace(relTypes))
                query += $"&rel_types={Uri.EscapeDataString(relTypes)}";

            var url = $"{BasePath}/subgraph?{query}";
            return await GetAsync<SubgraphResponseDto>(url, cancellationToken)
                   ?? new SubgraphResponseDto();
        }

        public async Task<PathResponseDto> GetPathAsync(
            string fromId,
            string toId,
            int maxDepth,
            CancellationToken cancellationToken = default)
        {
            var url =
                $"{BasePath}/paths" +
                $"?from_id={Uri.EscapeDataString(fromId)}" +
                $"&to_id={Uri.EscapeDataString(toId)}" +
                $"&max_depth={maxDepth}";

            return await GetAsync<PathResponseDto>(url, cancellationToken)
                   ?? new PathResponseDto { Found = false };
        }

        public async Task<SubgraphResponseDto> ExportAsync(
            ExportRequestDto request,
            CancellationToken cancellationToken = default)
        {
            var url = $"{BasePath}/export";
            using var httpRequest = new HttpRequestMessage(HttpMethod.Post, url)
            {
                Content = JsonContent.Create(request, options: PythonJson.Options)
            };
            using var response = await _httpClient.SendAsync(httpRequest, cancellationToken);
            await EnsureSuccess(response, url, cancellationToken);

            await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
            return await JsonSerializer.DeserializeAsync<SubgraphResponseDto>(stream, PythonJson.Options, cancellationToken)
                   ?? new SubgraphResponseDto();
        }

        public async Task<SchemaResponseDto> GetSchemaAsync(CancellationToken cancellationToken = default)
        {
            var url = $"{BasePath}/schema";
            return await GetAsync<SchemaResponseDto>(url, cancellationToken) ?? new SchemaResponseDto();
        }

        public async Task<StatsResponseDto> GetStatsAsync(CancellationToken cancellationToken = default)
        {
            var url = $"{BasePath}/stats";
            return await GetAsync<StatsResponseDto>(url, cancellationToken) ?? new StatsResponseDto();
        }

        /// <summary>
        /// Forward-relays the remote SSE path stream. Each complete SSE event frame
        /// (ending with a blank line) is passed to <paramref name="onSseFrame"/> verbatim,
        /// re-appended with the trailing "\n\n" so downstream HTTP clients see valid SSE frames.
        /// </summary>
        public async Task StreamPathsAsync(
            string fromId,
            string toId,
            int maxDepth,
            int limit,
            Func<string, Task> onSseFrame,
            CancellationToken cancellationToken = default)
        {
            var url =
                $"{BasePath}/paths/stream" +
                $"?from_id={Uri.EscapeDataString(fromId)}" +
                $"&to_id={Uri.EscapeDataString(toId)}" +
                $"&max_depth={maxDepth}" +
                $"&limit={limit}";

            _logger.LogInformation("Calling Python KG stream {Endpoint}", url);

            using var httpRequest = new HttpRequestMessage(HttpMethod.Get, url);
            httpRequest.Headers.Accept.Clear();
            httpRequest.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("text/event-stream"));

            using var response = await _httpClient.SendAsync(
                httpRequest,
                HttpCompletionOption.ResponseHeadersRead,
                cancellationToken);

            await EnsureSuccess(response, url, cancellationToken);

            try
            {
                await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
                using var reader = new StreamReader(stream);

                var sb = new StringBuilder();

                while (!reader.EndOfStream && !cancellationToken.IsCancellationRequested)
                {
                    var line = await reader.ReadLineAsync();
                    if (line is null) break;

                    _logger.LogTrace("KG SSE line: {Line}", line);

                    if (line.Length == 0)
                    {
                        if (sb.Length > 0)
                        {
                            var frame = sb.ToString() + "\n\n";
                            sb.Clear();
                            await onSseFrame(frame);
                        }
                        continue;
                    }

                    sb.AppendLine(line);
                }

                if (sb.Length > 0)
                {
                    var frame = sb.ToString() + "\n\n";
                    await onSseFrame(frame);
                }

                _logger.LogInformation("Python KG stream {Endpoint} completed", url);
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception ex)
            {
                string fallbackError = "";
                try { fallbackError = await response.Content.ReadAsStringAsync(cancellationToken); }
                catch { }

                _logger.LogError(ex, "Error streaming KG paths {Endpoint}. Fallback body: {Body}", url, fallbackError);
                throw;
            }
        }

        private async Task<T?> GetAsync<T>(string url, CancellationToken cancellationToken)
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, url);
            using var response = await _httpClient.SendAsync(request, cancellationToken);
            await EnsureSuccess(response, url, cancellationToken);

            await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
            return await JsonSerializer.DeserializeAsync<T>(stream, PythonJson.Options, cancellationToken);
        }

        private async Task EnsureSuccess(HttpResponseMessage response, string url, CancellationToken cancellationToken)
        {
            if (response.IsSuccessStatusCode) return;

            var body = await response.Content.ReadAsStringAsync(cancellationToken);
            _logger.LogError("Python KG {Endpoint} failed with {StatusCode}: {Body}",
                url, (int)response.StatusCode, body);

            throw new HttpRequestException(
                $"Knowledge Graph API call to {url} failed with status {(int)response.StatusCode}.",
                inner: null,
                statusCode: response.StatusCode);
        }
    }
}
