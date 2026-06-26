using Cbrain.DTOs.Python.Requests;
using Cbrain.DTOs.Python.Responses;
using DocumentFormat.OpenXml.Wordprocessing;
using Microsoft.Extensions.Options;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Cbrain.Infrastructure.External.Python
{
    public class PythonAiClient
    {
        private readonly HttpClient _httpClient;
        private readonly PythonApiSettings _settings;
        private readonly ILogger<PythonAiClient> _logger;
        private static readonly JsonSerializerOptions JsonOptions = new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
        };

        public PythonAiClient(
            HttpClient httpClient,
            IOptions<PythonApiSettings> options,
            ILogger<PythonAiClient> logger)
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
        public async Task StreamFinalResponse(
             PythonChatRequest request,
             Func<string, Task> onChunk)
        {
            const string endpoint = "chat/stream_final_response";

            _logger.LogInformation(
                "Calling Python {Endpoint} for user {UserId}, org {OrgId}, KB {KnowledgeBaseId}",
                endpoint, request.UserID, request.OrganizationID, request.KnowledgeBaseID);

            var httpRequest = new HttpRequestMessage(HttpMethod.Post, endpoint)
            {
                Content = JsonContent.Create(request, options: PythonJson.Options)
            };

            var response = await _httpClient.SendAsync(
                httpRequest,
                HttpCompletionOption.ResponseHeadersRead);

            if (!response.IsSuccessStatusCode)
            {
                var errorBody = await response.Content.ReadAsStringAsync();
                _logger.LogError(
                    "Python {Endpoint} failed with {StatusCode}: {ErrorBody}",
                    endpoint, (int)response.StatusCode, errorBody);
                response.EnsureSuccessStatusCode();
            }
            response.EnsureSuccessStatusCode();

            try
            {
                using var stream = await response.Content.ReadAsStreamAsync();
                using var reader = new StreamReader(stream);

                while (!reader.EndOfStream)
                {
                    string? line = await reader.ReadLineAsync();

                    _logger.LogTrace("Python {Endpoint} chunk: {Chunk}", endpoint, line);

                    if (!string.IsNullOrWhiteSpace(line))
                        await onChunk(line);
                }

                _logger.LogInformation("Python {Endpoint} stream completed for user {UserId}", endpoint, request.UserID);
            }
            catch (Exception ex)
            {
                string fallbackError = "";

                try
                {
                    fallbackError = await response.Content.ReadAsStringAsync();
                }
                catch
                {
                }

                _logger.LogError(ex,
                    "Error streaming from Python {Endpoint}. Fallback body: {Body}",
                    endpoint, fallbackError);

                throw;
            }
        }
        public async Task<string> SummarizeSessionAsync(
             PythonSessionSummaryRequest request,
             CancellationToken cancellationToken = default)
        {
            const string endpoint = "chat/update_summary";

            _logger.LogInformation(
                "Calling Python {Endpoint}",
                endpoint);

            using var httpRequest = new HttpRequestMessage(HttpMethod.Post, endpoint);

            var json = JsonSerializer.Serialize(request, JsonOptions);
            httpRequest.Content = new StringContent(json, Encoding.UTF8, "application/json");

            var response = await _httpClient.SendAsync(httpRequest, cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                var body = await response.Content.ReadAsStringAsync(cancellationToken);
                _logger.LogError(
                    "Python {Endpoint} failed with {StatusCode}: {ErrorBody}",
                    endpoint, (int)response.StatusCode, body);

                throw new InvalidOperationException(
                    $"Python session summary failed with status {response.StatusCode}");
            }

            var responseJson = await response.Content.ReadAsStringAsync(cancellationToken);
            var result = JsonSerializer.Deserialize<PythonSessionSummaryResponse>(responseJson, JsonOptions)
                         ?? throw new InvalidOperationException("Invalid Python session summary response.");

            _logger.LogInformation("Python {Endpoint} completed", endpoint);

            return result.Summary;
        }

        public async Task<string> SummarizeUserAsync(
            PythonUserSummaryRequest request,
            CancellationToken cancellationToken = default)
        {
            const string endpoint = "/api/summaries/user";

            _logger.LogInformation(
                "Calling Python {Endpoint}",
                endpoint);

            using var httpRequest = new HttpRequestMessage(HttpMethod.Post, endpoint);

            var json = JsonSerializer.Serialize(request, JsonOptions);
            httpRequest.Content = new StringContent(json, Encoding.UTF8, "application/json");

            var response = await _httpClient.SendAsync(httpRequest, cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                var body = await response.Content.ReadAsStringAsync(cancellationToken);
                _logger.LogError(
                    "Python {Endpoint} failed with {StatusCode}: {ErrorBody}",
                    endpoint, (int)response.StatusCode, body);

                throw new InvalidOperationException(
                    $"Python user summary failed with status {response.StatusCode}");
            }

            var responseJson = await response.Content.ReadAsStringAsync(cancellationToken);
            var result = JsonSerializer.Deserialize<PythonUserSummaryResponse>(responseJson, JsonOptions)
                         ?? throw new InvalidOperationException("Invalid Python user summary response.");

            _logger.LogInformation("Python {Endpoint} completed", endpoint);

            return result.Summary;
        }

        public async Task<string> ExtractStandardsFromUploadAsync(
            PythonExtractStandardsRequest request,
            CancellationToken cancellationToken = default)
        {
            if (request is null)
                throw new ArgumentNullException(nameof(request));

            if (string.IsNullOrWhiteSpace(request.OrgID))
                throw new ArgumentException("OrgID is required.", nameof(request));

            if (string.IsNullOrWhiteSpace(request.BlobUrl))
                throw new ArgumentException("BlobUrl is required.", nameof(request));

            var url = $"chat/extract_standards?orgID={Uri.EscapeDataString(request.OrgID)}";

            if (!string.IsNullOrWhiteSpace(request.UserID))
                url += $"&userID={Uri.EscapeDataString(request.UserID)}";

            _logger.LogInformation(
                "Calling Python {Endpoint} for org {OrgId}, user {UserId}",
                url, request.OrgID, request.UserID);

            using var httpRequest = new HttpRequestMessage(HttpMethod.Post, url)
            {
                Content = JsonContent.Create(
                    new { blobUrl = request.BlobUrl },
                    options: PythonJson.Options)
            };

            var response = await _httpClient.SendAsync(httpRequest, cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                var body = await response.Content.ReadAsStringAsync(cancellationToken);
                _logger.LogError(
                    "Python {Endpoint} failed with {StatusCode}: {ErrorBody}",
                    url, (int)response.StatusCode, body);

                response.EnsureSuccessStatusCode();
            }

            _logger.LogInformation("Python {Endpoint} completed for org {OrgId}", url, request.OrgID);

            return await response.Content.ReadAsStringAsync(cancellationToken);
        }

        public async Task<PythonPromptAnalyzeResponse> AnalyzePromptAsync(
            PythonPromptAnalyzeRequest request,
            CancellationToken cancellationToken = default)
        {
            const string endpoint = "chat/analyze";

            _logger.LogInformation(
                "Calling Python {Endpoint}, promptLength: {PromptLength}",
                endpoint, request.Prompt?.Length ?? 0);

            using var httpRequest = new HttpRequestMessage(HttpMethod.Post, endpoint)
            {
                Content = JsonContent.Create(request, options: PythonJson.Options)
            };

            var response = await _httpClient.SendAsync(httpRequest, cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                var body = await response.Content.ReadAsStringAsync(cancellationToken);
                _logger.LogError(
                    "Python {Endpoint} failed with {StatusCode}: {ErrorBody}",
                    endpoint, (int)response.StatusCode, body);
                throw new InvalidOperationException($"Python analyze failed with status {response.StatusCode}");
            }

            await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
            var result = await JsonSerializer.DeserializeAsync<PythonPromptAnalyzeResponse>(stream, PythonJson.Options, cancellationToken);

            _logger.LogInformation(
                "Python {Endpoint} completed, suggestions: {SuggestionCount}",
                endpoint, result?.Suggestions?.Count ?? 0);

            return result ?? new PythonPromptAnalyzeResponse();
        }

        public async Task<string?> GenerateTitleAsync(
              string message,
              CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(message))
                return null;

            const string endpoint = "chat/generate_title";
            const int maxCharsForQuery = 500;
            var input = message.Length > maxCharsForQuery
                ? message[..maxCharsForQuery]
                : message;

            _logger.LogInformation(
                "Calling Python {Endpoint}, inputLength: {InputLength}",
                endpoint, input.Length);

            var url = $"{endpoint}?message={Uri.EscapeDataString(input)}";

            using var response = await _httpClient.PostAsync(url, content: null, cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                var body = await response.Content.ReadAsStringAsync(cancellationToken);
                _logger.LogError(
                    "Python {Endpoint} failed with {StatusCode}: {ErrorBody}",
                    endpoint, (int)response.StatusCode, body);
                return null;
            }

            var result = await response.Content.ReadFromJsonAsync<GenerateTitleResponse>(
                options: PythonJson.Options,
                cancellationToken: cancellationToken);

            var title = result?.Title?.Trim();
            _logger.LogInformation("Python {Endpoint} returned title: \"{Title}\"", endpoint, title);

            return title;
        }

        private sealed class GenerateTitleResponse
        {
            public string? Title { get; set; }
        }

        public async Task StreamHypothesisTest(
            HypothesisTestRequestDto request,
            Func<string, Task> onSseFrame,
            CancellationToken cancellationToken = default)
        {
            const string endpoint = "api/v1/hypothesis/test/stream";

            _logger.LogInformation(
                "Calling Python {Endpoint} for user {UserId}, hasDataset: {HasDataset}, datasetCount: {DatasetCount}, async: {AsyncExecution}",
                endpoint,
                request.UserId,
                request.DatasetPaths is { Count: > 0 },
                request.DatasetPaths?.Count ?? 0,
                request.AsyncExecution);

            if (request.DatasetPaths is { Count: > 0 })
            {
                for (int i = 0; i < request.DatasetPaths.Count; i++)
                {
                    _logger.LogInformation(
                        "DatasetPath[{Index}] = {Url}",
                        i,
                        request.DatasetPaths[i]);
                }
            }
            else
            {
                _logger.LogInformation("No dataset paths sent to Python.");
            }

            var payloadJson = JsonSerializer.Serialize(request, PythonJson.Options);
            _logger.LogInformation("Python request payload JSON: {Payload}", payloadJson);


            using var httpRequest = new HttpRequestMessage(HttpMethod.Post, endpoint)
            {
                Content = JsonContent.Create(request, options: PythonJson.Options)
            };

            using var response = await _httpClient.SendAsync(
                httpRequest,
                HttpCompletionOption.ResponseHeadersRead,
                cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                var errorBody = await response.Content.ReadAsStringAsync(cancellationToken);
                _logger.LogError(
                    "Python {Endpoint} failed with {StatusCode}: {ErrorBody}",
                    endpoint, (int)response.StatusCode, errorBody);
                response.EnsureSuccessStatusCode();
            }

            try
            {
                await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
                using var reader = new StreamReader(stream);

                // Accumulate one SSE event (ends with blank line)
                var sb = new StringBuilder();

                while (!reader.EndOfStream && !cancellationToken.IsCancellationRequested)
                {
                    var line = await reader.ReadLineAsync();
                    if (line is null) break;

                    _logger.LogTrace("Python {Endpoint} SSE line: {Line}", endpoint, line);

                    if (line.Length == 0)
                    {
                        // End of an SSE event frame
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

                // Flush any trailing frame
                if (sb.Length > 0)
                {
                    var frame = sb.ToString() + "\n\n";
                    await onSseFrame(frame);
                }

                _logger.LogInformation("Python {Endpoint} stream completed", endpoint);
            }
            catch (Exception ex)
            {
                string fallbackError = "";
                try
                {
                    fallbackError = await response.Content.ReadAsStringAsync(cancellationToken);
                }
                catch { }

                _logger.LogError(ex,
                    "Error streaming from Python {Endpoint}. Fallback body: {Body}",
                    endpoint, fallbackError);

                throw;
            }
        }

        public async Task StreamRagV5(
            RagStreamRequestDto request,
            Func<string, Task> onSseFrame,
            CancellationToken cancellationToken = default)
        {
            if (request.DatasetPaths is { Count: > 0 } || request.LlmSelection is not null)
            {
                const string endpoint = "api/v1/rag/retrieve/v5";

                _logger.LogInformation(
                    "Calling Python RAG POST {Endpoint} for user {UserId}, datasetCount: {DatasetCount}, async: {AsyncExecution}, llmProvider: {LlmProvider}, llmModelKey: {LlmModelKey}",
                    endpoint,
                    request.UserId,
                    request.DatasetPaths.Count,
                    request.AsyncExecution,
                    request.LlmSelection?.Provider,
                    request.LlmSelection?.ModelKey);

                using var postRequest = new HttpRequestMessage(HttpMethod.Post, endpoint)
                {
                    Content = JsonContent.Create(request, options: PythonJson.Options)
                };

                using var postResponse = await _httpClient.SendAsync(
                    postRequest,
                    HttpCompletionOption.ResponseHeadersRead,
                    cancellationToken);

                if (!postResponse.IsSuccessStatusCode)
                {
                    var errorBody = await postResponse.Content.ReadAsStringAsync(cancellationToken);
                    _logger.LogError(
                        "Python RAG POST {Endpoint} failed with {StatusCode} for llmProvider {LlmProvider}, llmModelKey {LlmModelKey}: {ErrorBody}",
                        endpoint,
                        (int)postResponse.StatusCode,
                        request.LlmSelection?.Provider,
                        request.LlmSelection?.ModelKey,
                        errorBody);

                    if ((int)postResponse.StatusCode == StatusCodes.Status400BadRequest)
                    {
                        throw new InvalidOperationException(
                            $"Python RAG validation failed for llmProvider {request.LlmSelection?.Provider ?? "(none)"}, llmModelKey {request.LlmSelection?.ModelKey ?? "(none)"}: {errorBody}");
                    }

                    postResponse.EnsureSuccessStatusCode();
                }

                try
                {
                    await using var stream = await postResponse.Content.ReadAsStreamAsync(cancellationToken);
                    using var reader = new StreamReader(stream);

                    var sb = new StringBuilder();

                    while (!reader.EndOfStream && !cancellationToken.IsCancellationRequested)
                    {
                        var line = await reader.ReadLineAsync();
                        if (line is null) break;

                        _logger.LogTrace("Python RAG POST {Endpoint} SSE line: {Line}", endpoint, line);

                        if (line.Length == 0)
                        {
                            if (sb.Length > 0)
                            {
                                var content = sb.ToString();
                                sb.Clear();

                                var frame = content.StartsWith("data: ") ? content + "\n\n" : "data: " + content + "\n\n";
                                await onSseFrame(frame);
                            }
                            continue;
                        }

                        sb.AppendLine(line);
                    }

                    if (sb.Length > 0)
                    {
                        var content = sb.ToString();
                        var frame = content.StartsWith("data: ") ? content + "\n\n" : "data: " + content + "\n\n";
                        await onSseFrame(frame);
                    }

                    _logger.LogInformation("Python RAG POST {Endpoint} completed", endpoint);
                }
                catch (Exception ex)
                {
                    string fallbackError = "";
                    try
                    {
                        fallbackError = await postResponse.Content.ReadAsStringAsync(cancellationToken);
                    }
                    catch { }

                    _logger.LogError(ex, "Error streaming from Python RAG {Endpoint}. Fallback body: {Body}", endpoint, fallbackError);
                    throw;
                }

                return;
            }

            var url = $"api/v1/rag/retrieve/v5?query={Uri.EscapeDataString(request.Question)}";

            _logger.LogInformation("Calling Python RAG GET {Endpoint}", url);

            using var httpRequest = new HttpRequestMessage(HttpMethod.Get, url);

            using var response = await _httpClient.SendAsync(
                httpRequest,
                HttpCompletionOption.ResponseHeadersRead,
                cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                var errorBody = await response.Content.ReadAsStringAsync(cancellationToken);
                _logger.LogError("Python RAG GET {Endpoint} failed with {StatusCode}: {ErrorBody}",
                    url, (int)response.StatusCode, errorBody);
                response.EnsureSuccessStatusCode();
            }

            try
            {
                await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
                using var reader = new StreamReader(stream);

                // Accumulate SSE events (ends with blank line) or handle single JSON response
                var sb = new StringBuilder();

                while (!reader.EndOfStream && !cancellationToken.IsCancellationRequested)
                {
                    var line = await reader.ReadLineAsync();
                    if (line is null) break;

                    _logger.LogTrace("Python RAG GET {Endpoint} SSE line: {Line}", url, line);

                    if (line.Length == 0)
                    {
                        if (sb.Length > 0)
                        {
                            var content = sb.ToString();
                            sb.Clear();

                            // Ensure frame is SSE-compliant (starts with data: )
                            // If Python returns raw JSON string, wrap it.
                            var frame = content.StartsWith("data: ") ? content + "\n\n" : "data: " + content + "\n\n";
                            await onSseFrame(frame);
                        }
                        continue;
                    }

                    sb.AppendLine(line);
                }

                if (sb.Length > 0)
                {
                    var content = sb.ToString();
                    var frame = content.StartsWith("data: ") ? content + "\n\n" : "data: " + content + "\n\n";
                    await onSseFrame(frame);
                }

                _logger.LogInformation("Python RAG GET {Endpoint} completed", url);
            }
            catch (Exception ex)
            {
                string fallbackError = "";
                try
                {
                    fallbackError = await response.Content.ReadAsStringAsync(cancellationToken);
                }
                catch { }

                _logger.LogError(ex, "Error streaming from Python RAG {Endpoint}. Fallback body: {Body}", url, fallbackError);
                throw;
            }
        }

        public async Task StreamReviewerThree(
            ReviewerStreamRequestDto request,
            Func<string, Task> onSseFrame,
            CancellationToken cancellationToken = default)
        {
            const string endpoint = "api/v1/reviewer-three/test/stream";

            _logger.LogInformation(
                "Calling Python Reviewer Three POST {Endpoint} for user {UserId}, datasetCount: {DatasetCount}, hasFeedback: {HasFeedback}, previousReviewEvents: {PreviousReviewEvents}",
                endpoint,
                request.UserId,
                request.DatasetPaths.Count,
                !string.IsNullOrWhiteSpace(request.Feedback),
                request.PreviousReviews.Events.Count);

            using var httpRequest = new HttpRequestMessage(HttpMethod.Post, endpoint)
            {
                Content = JsonContent.Create(request, options: PythonJson.Options)
            };

            using var response = await _httpClient.SendAsync(
                httpRequest,
                HttpCompletionOption.ResponseHeadersRead,
                cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                var errorBody = await response.Content.ReadAsStringAsync(cancellationToken);
                _logger.LogError(
                    "Python Reviewer Three POST {Endpoint} failed with {StatusCode}: {ErrorBody}",
                    endpoint, (int)response.StatusCode, errorBody);
                response.EnsureSuccessStatusCode();
            }

            try
            {
                await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
                using var reader = new StreamReader(stream);

                var sb = new StringBuilder();

                while (!reader.EndOfStream && !cancellationToken.IsCancellationRequested)
                {
                    var line = await reader.ReadLineAsync();
                    if (line is null) break;

                    _logger.LogTrace("Python Reviewer Three POST {Endpoint} SSE line: {Line}", endpoint, line);

                    if (line.Length == 0)
                    {
                        if (sb.Length > 0)
                        {
                            var content = sb.ToString();
                            sb.Clear();

                            var frame = content.StartsWith("data: ") ? content + "\n\n" : "data: " + content + "\n\n";
                            await onSseFrame(frame);
                        }
                        continue;
                    }

                    sb.AppendLine(line);
                }

                if (sb.Length > 0)
                {
                    var content = sb.ToString();
                    var frame = content.StartsWith("data: ") ? content + "\n\n" : "data: " + content + "\n\n";
                    await onSseFrame(frame);
                }

                _logger.LogInformation("Python Reviewer Three POST {Endpoint} completed", endpoint);
            }
            catch (Exception ex)
            {
                string fallbackError = "";
                try
                {
                    fallbackError = await response.Content.ReadAsStringAsync(cancellationToken);
                }
                catch { }

                _logger.LogError(ex, "Error streaming from Python Reviewer Three {Endpoint}. Fallback body: {Body}", endpoint, fallbackError);
                throw;
            }
        }
        public async Task<PythonRefineQueryResponse> RefineQueryAsync(PythonRefineQueryRequest request, CancellationToken cancellationToken = default)
        {
            const string endpoint = "api/v1/rag/analyze-prompt";

            _logger.LogInformation("Calling Python {Endpoint}", endpoint);

            var response = await _httpClient.PostAsJsonAsync(endpoint, request, PythonJson.Options, cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                var body = await response.Content.ReadAsStringAsync(cancellationToken);
                _logger.LogError(
                "Python {Endpoint} failed with {StatusCode}: {ErrorBody}",
                endpoint, (int)response.StatusCode, body);

                throw new InvalidOperationException(
                $"Python refine query failed with status {response.StatusCode}");
            }

            var result = await response.Content.ReadFromJsonAsync<PythonRefineQueryResponse>(
               PythonJson.Options, cancellationToken)
               ?? throw new InvalidOperationException("Python refine query returned an empty response.");
            if (string.IsNullOrWhiteSpace(result.Suggestion))
                throw new InvalidOperationException("Python refine query response is missing suggestion.");

            _logger.LogInformation("Python {Endpoint} completed", endpoint);
            return result;
        }
    }
}

