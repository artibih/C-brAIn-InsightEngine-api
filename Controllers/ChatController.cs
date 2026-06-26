using Cbrain.Application.Helpers;
using Cbrain.Application.Config;
using Cbrain.Application.Interfaces;
using Cbrain.DTOs.Common;
using Cbrain.DTOs.Frontend.Requests;
using Cbrain.DTOs.Requests;
using DocumentFormat.OpenXml.EMMA;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Cbrain.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class ChatController : ControllerBase
    {
        private readonly IChatService _chatService;
        private readonly ILlmSelectionResolver _llmSelectionResolver;
        private readonly ILogger<ChatController> _logger;

        public ChatController(
            IChatService chatService,
            ILlmSelectionResolver llmSelectionResolver,
            ILogger<ChatController> logger)
        {
            _chatService = chatService;
            _llmSelectionResolver = llmSelectionResolver;
            _logger = logger;
        }

        /// <summary>
        /// Get a chat session with messages.
        /// </summary>
        [HttpGet("{id:guid}")]
        public async Task<ActionResult<ApiResponse<ChatSessionWithMessagesDto>>> GetById(
            Guid id,
            [FromQuery] int? lastNMessages,
            CancellationToken cancellationToken)
        {
            try
            {
                var organizationId = User.GetOrganizationId();
                var userId = User.GetUserId();

                var result = await _chatService.GetSessionWithMessagesAsync(
                    id,
                    organizationId,
                    userId,
                    lastNMessages,
                    cancellationToken);

                return Ok(ApiResponse<ChatSessionWithMessagesDto>.Ok(result));
            }
            catch (InvalidOperationException ex)
            {
                _logger.LogWarning(ex, "Session {SessionId} not found", id);

                var error = new ApiError
                {
                    Code = "NOT_FOUND",
                    Description = ex.Message
                };

                return NotFound(ApiResponse<ChatSessionWithMessagesDto>.Fail(
                    "Chat session not found.",
                    new List<ApiError> { error }));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unexpected error while getting chat session {SessionId}", id);

                var error = new ApiError
                {
                    Code = "UNEXPECTED_ERROR",
                    Description = "An unexpected error occurred while retrieving the chat session."
                };

                return StatusCode(500, ApiResponse<ChatSessionWithMessagesDto>.Fail(
                    "Unexpected error.",
                    new List<ApiError> { error }));
            }
        }

        /// <summary>
        /// List configured LLM provider/model options and per-mode defaults.
        /// </summary>
        [HttpGet("llm-options")]
        public ActionResult<ApiResponse<LlmOptionsDto>> GetLlmOptions()
        {
            try
            {
                return Ok(ApiResponse<LlmOptionsDto>.Ok(_llmSelectionResolver.GetOptions()));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unexpected error while listing LLM options");

                var error = new ApiError
                {
                    Code = "UNEXPECTED_ERROR",
                    Description = "An unexpected error occurred while listing LLM options."
                };

                return StatusCode(500, ApiResponse<LlmOptionsDto>.Fail(
                    "Unexpected error.",
                    new List<ApiError> { error }));
            }
        }

        /// <summary>
        /// List supported reviewer parameter options and defaults.
        /// </summary>
        [HttpGet("reviewer-parameter-options")]
        public ActionResult<ApiResponse<ReviewerParameterOptionsDto>> GetReviewerParameterOptions()
        {
            return Ok(ApiResponse<ReviewerParameterOptionsDto>.Ok(ReviewerParameterCatalog.GetOptions()));
        }

        /// <summary>
        /// List chat sessions for the current user's organization (paged + searchable).
        /// </summary>
        [HttpGet("sessions")]
        public async Task<ActionResult<ApiResponse<PagedResult<ChatSessionSummaryDto>>>> GetSessions(
            [FromQuery] int pageNumber = 1,
            [FromQuery] int pageSize = 20,
            [FromQuery] string? search = null,
            [FromQuery] Guid? knowledgeBaseId = null,
            [FromQuery] string? modelProvider = null,
            CancellationToken cancellationToken = default)
        {
            try
            {
                if (pageNumber <= 0 || pageSize <= 0)
                {
                    var error = new ApiError
                    {
                        Code = "VALIDATION_ERROR",
                        Description = "PageNumber and PageSize must be greater than zero."
                    };

                    return BadRequest(ApiResponse<PagedResult<ChatSessionSummaryDto>>.Fail(
                        "Invalid pagination parameters.",
                        new List<ApiError> { error }));
                }

                var organizationId = User.GetOrganizationId();

                var result = await _chatService.GetSessionsAsync(
                    organizationId,
                    pageNumber,
                    pageSize,
                    search,
                    knowledgeBaseId,
                    modelProvider,
                    cancellationToken);

                return Ok(ApiResponse<PagedResult<ChatSessionSummaryDto>>.Ok(result));
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Unexpected error while listing chat sessions for current org (page: {Page}, size: {Size})",
                    pageNumber, pageSize);

                var error = new ApiError
                {
                    Code = "UNEXPECTED_ERROR",
                    Description = "An unexpected error occurred while listing chat sessions."
                };

                return StatusCode(500, ApiResponse<PagedResult<ChatSessionSummaryDto>>.Fail(
                    "Unexpected error.",
                    new List<ApiError> { error }));
            }
        }

        /// <summary>
        /// List chat sessions for the current user in their organization.
        /// </summary>
        [HttpGet("user")]
        public async Task<ActionResult<ApiResponse<IReadOnlyList<ChatSessionSummaryDto>>>> GetForUser(
            CancellationToken cancellationToken)
        {
            try
            {
                var organizationId = User.GetOrganizationId();
                var userId = User.GetUserId();

                var sessions = await _chatService.GetSessionsForUserAsync(
                    organizationId,
                    userId,
                    cancellationToken);

                return Ok(ApiResponse<IReadOnlyList<ChatSessionSummaryDto>>.Ok(sessions));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unexpected error while listing chat sessions for current user");

                var error = new ApiError
                {
                    Code = "UNEXPECTED_ERROR",
                    Description = "An unexpected error occurred while listing user chat sessions."
                };

                return StatusCode(500, ApiResponse<IReadOnlyList<ChatSessionSummaryDto>>.Fail(
                    "Unexpected error.",
                    new List<ApiError> { error }));
            }
        }

        /// <summary>
        /// Soft delete a chat session (and its messages) for the current user's org.
        /// </summary>
        [HttpDelete("{id:guid}")]
        public async Task<ActionResult<ApiResponse>> SoftDelete(
            Guid id,
            CancellationToken cancellationToken)
        {
            try
            {
                var organizationId = User.GetOrganizationId();
                var requestedByUserId = User.GetUserId();

                await _chatService.SoftDeleteSessionAsync(
                    id,
                    organizationId,
                    requestedByUserId,
                    cancellationToken);

                return Ok(ApiResponse.Ok("Chat session deleted (soft delete)."));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unexpected error while deleting chat session {SessionId}", id);

                var error = new ApiError
                {
                    Code = "UNEXPECTED_ERROR",
                    Description = "An unexpected error occurred while deleting the chat session."
                };

                return StatusCode(500, ApiResponse.Fail(
                    "Unexpected error.",
                    new List<ApiError> { error }));
            }
        }

        /// <summary>
        /// Submit or update feedback for a specific chat message.
        /// </summary>
        [HttpPost("{sessionId:guid}/messages/{messageId:guid}/feedback")]
        public async Task<ActionResult<ApiResponse<ChatMessageDto>>> SubmitMessageFeedback(
            Guid sessionId,
            Guid messageId,
            [FromBody] SubmitChatMessageFeedbackRequest request,
            CancellationToken cancellationToken)
        {
            try
            {
                var organizationId = User.GetOrganizationId();
                var userId = User.GetUserId();

                var result = await _chatService.SubmitMessageFeedbackAsync(
                    messageId,
                    sessionId,
                    organizationId,
                    userId,
                    request,
                    cancellationToken);

                return Ok(ApiResponse<ChatMessageDto>.Ok(result, "Feedback submitted."));
            }
            catch (KeyNotFoundException ex)
            {
                _logger.LogWarning(
                    ex,
                    "Not found error submitting feedback for message {MessageId}",
                    messageId);

                return NotFound(ApiResponse<ChatMessageDto>.Fail(
                    ex.Message,
                    new List<ApiError>
                    {
                        new ApiError { Code = "NOT_FOUND", Description = ex.Message }
                    }));
            }
            catch (ArgumentException ex)
            {
                _logger.LogWarning(
                    ex,
                    "Validation error submitting feedback for message {MessageId}",
                    messageId);

                return BadRequest(ApiResponse<ChatMessageDto>.Fail(
                    ex.Message,
                    new List<ApiError>
                    {
                        new ApiError { Code = "VALIDATION_ERROR", Description = ex.Message }
                    }));
            }
            catch (InvalidOperationException ex)
            {
                _logger.LogWarning(
                    ex,
                    "Validation error submitting feedback for message {MessageId}",
                    messageId);

                return BadRequest(ApiResponse<ChatMessageDto>.Fail(
                    ex.Message,
                    new List<ApiError>
                    {
                        new ApiError { Code = "VALIDATION_ERROR", Description = ex.Message }
                    }));
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Unexpected error submitting feedback for message {MessageId}",
                    messageId);

                return StatusCode(500, ApiResponse<ChatMessageDto>.Fail(
                    "Unexpected error.",
                    new List<ApiError>
                    {
                        new ApiError
                        {
                            Code = "UNEXPECTED_ERROR",
                            Description = "An unexpected error occurred while submitting message feedback."
                        }
                    }));
            }
        }

        /// <summary>
        /// Clears feedback for a specific chat message.
        /// </summary>
        [HttpDelete("{sessionId:guid}/messages/{messageId:guid}/feedback")]
        public async Task<ActionResult<ApiResponse<ChatMessageDto>>> DeleteMessageFeedback(
            Guid sessionId,
            Guid messageId,
            CancellationToken cancellationToken)
        {
            try
            {
                var organizationId = User.GetOrganizationId();
                var userId = User.GetUserId();

                var result = await _chatService.DeleteMessageFeedbackAsync(
                    messageId,
                    sessionId,
                    organizationId,
                    userId,
                    cancellationToken);

                return Ok(ApiResponse<ChatMessageDto>.Ok(result, "Message feedback cleared."));
            }
            catch (KeyNotFoundException ex)
            {
                _logger.LogWarning(
                    ex,
                    "Not found error clearing feedback for message {MessageId}",
                    messageId);

                return NotFound(ApiResponse<ChatMessageDto>.Fail(
                    ex.Message,
                    new List<ApiError>
                    {
                        new ApiError { Code = "NOT_FOUND", Description = ex.Message }
                    }));
            }
            catch (ArgumentException ex)
            {
                _logger.LogWarning(
                    ex,
                    "Validation error clearing feedback for message {MessageId}",
                    messageId);

                return BadRequest(ApiResponse<ChatMessageDto>.Fail(
                    ex.Message,
                    new List<ApiError>
                    {
                        new ApiError { Code = "VALIDATION_ERROR", Description = ex.Message }
                    }));
            }
            catch (InvalidOperationException ex)
            {
                _logger.LogWarning(
                    ex,
                    "Validation error clearing feedback for message {MessageId}",
                    messageId);

                return BadRequest(ApiResponse<ChatMessageDto>.Fail(
                    ex.Message,
                    new List<ApiError>
                    {
                        new ApiError { Code = "VALIDATION_ERROR", Description = ex.Message }
                    }));
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Unexpected error clearing feedback for message {MessageId}",
                    messageId);

                return StatusCode(500, ApiResponse<ChatMessageDto>.Fail(
                    "Unexpected error.",
                    new List<ApiError>
                    {
                        new ApiError
                        {
                            Code = "UNEXPECTED_ERROR",
                            Description = "An unexpected error occurred while clearing message feedback."
                        }
                    }));
            }
        }
        /// <summary>
        /// Stream a chat response (SSE) for the given message.
        /// </summary>
        [HttpPost("stream")]
        public async Task<IActionResult> Stream(
         [FromBody] SendMessageRequest req,
         CancellationToken cancellationToken)
        {
            Response.Headers.CacheControl = "no-cache";
            Response.Headers.Connection = "keep-alive";
            Response.ContentType = "text/event-stream";

            var orgId = User.GetOrganizationId();
            var userId = User.GetUserId();

            try
            {
                await _chatService.StreamMessage(
                    req,
                    orgId,
                    userId,
                    async sseFrame =>
                    {
                        cancellationToken.ThrowIfCancellationRequested();

                        // Expecting full SSE frames from ChatService/Python client, e.g.:
                        // "data: {...}\n\n" (or "event: x\ndata: ...\n\n")
                        await Response.WriteAsync(sseFrame, cancellationToken);
                        await Response.Body.FlushAsync(cancellationToken);
                    },
                    cancellationToken);

                return new EmptyResult();
            }
            catch (InvalidOperationException ex)
            {
                _logger.LogWarning(ex, "Validation error in stream request");

                HttpContext.Response.StatusCode = 400;

                await Response.WriteAsync(
                    $"event: error\ndata: {ex.Message}\n\n",
                    cancellationToken);

                await Response.Body.FlushAsync(cancellationToken);
                return new EmptyResult();
            }
            catch (OperationCanceledException)
            {
                return new EmptyResult();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unexpected error while streaming chat response");
                HttpContext.Response.StatusCode = 500;

                await Response.WriteAsync(
                    $"event: error\ndata: {ex.Message}\n\n",
                    cancellationToken);

                await Response.Body.FlushAsync(cancellationToken);
                return new EmptyResult();
            }
        }

        /// <summary>
        /// Stream a RAG chat response (SSE) for the given message.
        /// </summary>
        [HttpPost("ragstream")]
        public async Task<IActionResult> RagStream(
         [FromBody] SendMessageRagRequest req,
         CancellationToken cancellationToken)
        {
            Response.Headers.CacheControl = "no-cache";
            Response.Headers.Connection = "keep-alive";
            Response.ContentType = "text/event-stream";

            var orgId = User.GetOrganizationId();
            var userId = User.GetUserId();

            try
            {
                await _chatService.StreamRagMessage(
                    req,
                    orgId,
                    userId,
                    async sseFrame =>
                    {
                        cancellationToken.ThrowIfCancellationRequested();

                        await Response.WriteAsync(sseFrame, cancellationToken);
                        await Response.Body.FlushAsync(cancellationToken);
                    },
                    cancellationToken);

                return new EmptyResult();
            }
            catch (InvalidOperationException ex)
            {
                _logger.LogWarning(ex, "Validation error in RAG stream request");

                HttpContext.Response.StatusCode = 400;

                await Response.WriteAsync(
                    $"event: error\ndata: {ex.Message}\n\n",
                    cancellationToken);

                await Response.Body.FlushAsync(cancellationToken);
                return new EmptyResult();
            }
            catch (OperationCanceledException)
            {
                return new EmptyResult();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unexpected error while streaming RAG chat response");
                HttpContext.Response.StatusCode = 500;

                await Response.WriteAsync(
                    $"event: error\ndata: {ex.Message}\n\n",
                    cancellationToken);

                await Response.Body.FlushAsync(cancellationToken);
                return new EmptyResult();
            }
        }

        /// <summary>
        /// Stream a Reviewer chat response (SSE) for the given message.
        /// </summary>
        [HttpPost("reviewerstream")]
        public async Task<IActionResult> ReviewerStream(
         [FromBody] SendMessageReviewerRequest req,
         CancellationToken cancellationToken)
        {
            Response.Headers.CacheControl = "no-cache";
            Response.Headers.Connection = "keep-alive";
            Response.ContentType = "text/event-stream";

            var orgId = User.GetOrganizationId();
            var userId = User.GetUserId();

            try
            {
                await _chatService.StreamReviewerMessage(
                    req,
                    orgId,
                    userId,
                    async sseFrame =>
                    {
                        cancellationToken.ThrowIfCancellationRequested();

                        await Response.WriteAsync(sseFrame, cancellationToken);
                        await Response.Body.FlushAsync(cancellationToken);
                    },
                    cancellationToken);

                return new EmptyResult();
            }
            catch (InvalidOperationException ex)
            {
                _logger.LogWarning(ex, "Validation error in Reviewer stream request");

                HttpContext.Response.StatusCode = 400;

                await Response.WriteAsync(
                    $"event: error\ndata: {ex.Message}\n\n",
                    cancellationToken);

                await Response.Body.FlushAsync(cancellationToken);
                return new EmptyResult();
            }
            catch (OperationCanceledException)
            {
                return new EmptyResult();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unexpected error while streaming Reviewer chat response");
                HttpContext.Response.StatusCode = 500;

                await Response.WriteAsync(
                    $"event: error\ndata: {ex.Message}\n\n",
                    cancellationToken);

                await Response.Body.FlushAsync(cancellationToken);
                return new EmptyResult();
            }
        }

        /// <summary>
        /// Stream a Reviewer chat response (SSE) for the given message.
        /// </summary>
        [HttpPost("reviewerstream")]
        public async Task<IActionResult> ReviewerStream(
         [FromBody] SendMessageReviewerRequest req,
         CancellationToken cancellationToken)
        {
            Response.Headers.CacheControl = "no-cache";
            Response.Headers.Connection = "keep-alive";
            Response.ContentType = "text/event-stream";

            var orgId = User.GetOrganizationId();
            var userId = User.GetUserId();

            try
            {
                await _chatService.StreamReviewerMessage(
                    req,
                    orgId,
                    userId,
                    async sseFrame =>
                    {
                        cancellationToken.ThrowIfCancellationRequested();

                        await Response.WriteAsync(sseFrame, cancellationToken);
                        await Response.Body.FlushAsync(cancellationToken);
                    },
                    cancellationToken);

                return new EmptyResult();
            }
            catch (InvalidOperationException ex)
            {
                _logger.LogWarning(ex, "Validation error in Reviewer stream request");

                HttpContext.Response.StatusCode = 400;

                await Response.WriteAsync(
                    $"event: error\ndata: {ex.Message}\n\n",
                    cancellationToken);

                await Response.Body.FlushAsync(cancellationToken);
                return new EmptyResult();
            }
            catch (OperationCanceledException)
            {
                return new EmptyResult();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unexpected error while streaming Reviewer chat response");
                HttpContext.Response.StatusCode = 500;

                await Response.WriteAsync(
                    $"event: error\ndata: {ex.Message}\n\n",
                    cancellationToken);

                await Response.Body.FlushAsync(cancellationToken);
                return new EmptyResult();
            }
        }

        /// <summary>
        /// List chat sessions for the current user (paged + searchable).
        /// </summary>
        [HttpGet("sessions/me")]
        public async Task<ActionResult<ApiResponse<PagedResult<ChatSessionSummaryDto>>>> GetMySessions(
            [FromQuery] int pageNumber = 1,
            [FromQuery] int pageSize = 20,
            [FromQuery] string? search = null,
            [FromQuery] Guid? knowledgeBaseId = null,
            [FromQuery] string? modelProvider = null,
            CancellationToken cancellationToken = default)
        {
            try
            {
                var organizationId = User.GetOrganizationId();
                var userId = User.GetUserId();

                var result = await _chatService.GetSessionsForUserPagedAsync(
                    organizationId,
                    userId,
                    pageNumber,
                    pageSize,
                    search,
                    knowledgeBaseId,
                    modelProvider,
                    cancellationToken);

                return Ok(ApiResponse<PagedResult<ChatSessionSummaryDto>>.Ok(result));
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Unexpected error while listing chat sessions for current user (page: {Page}, size: {Size})",
                    pageNumber, pageSize);

                var error = new ApiError
                {
                    Code = "UNEXPECTED_ERROR",
                    Description = "An unexpected error occurred while listing user chat sessions."
                };

                return StatusCode(500, ApiResponse<PagedResult<ChatSessionSummaryDto>>.Fail(
                    "Unexpected error.",
                    new List<ApiError> { error }));
            }
        }
        /// <summary>
        /// Get the full conversation (all messages) for a saved session.
        /// </summary>
        [HttpGet("{sessionId:guid}/conversation")]
        public async Task<ActionResult<ApiResponse<ChatConversationDto>>> GetConversation(
            Guid sessionId,
            CancellationToken cancellationToken)
        {
            try
            {
                var organizationId = User.GetOrganizationId();
                var userId = User.GetUserId();

                var result = await _chatService.GetFullConversationAsync(
                    sessionId,
                    organizationId,
                    userId,
                    cancellationToken);

                return Ok(ApiResponse<ChatConversationDto>.Ok(result));
            }
            catch (InvalidOperationException ex)
            {
                _logger.LogWarning("Session {SessionId} not found for conversation retrieval", sessionId);

                var error = new ApiError
                {
                    Code = "NOT_FOUND",
                    Description = ex.Message
                };

                return NotFound(ApiResponse<ChatConversationDto>.Fail(
                    "Session not found.",
                    new List<ApiError> { error }));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unexpected error while fetching conversation for session {SessionId}", sessionId);

                var error = new ApiError
                {
                    Code = "UNEXPECTED_ERROR",
                    Description = "An unexpected error occurred."
                };

                return StatusCode(500, ApiResponse<ChatConversationDto>.Fail(
                    "Unexpected error.",
                    new List<ApiError> { error }));
            }
        }
        /// <summary>
        /// Search conversations by string across message content, with pagination.
        /// </summary>
        [HttpGet("search")]
        public async Task<ActionResult<ApiResponse<PagedResult<ChatConversationSummaryDto>>>> SearchConversations(
            [FromQuery] string query,
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 20,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(query))
            {
                var validationError = new ApiError
                {
                    Code = "INVALID_QUERY",
                    Description = "Search query cannot be empty."
                };
                return BadRequest(ApiResponse<PagedResult<ChatConversationSummaryDto>>.Fail(
                    "Invalid search query.",
                    new List<ApiError> { validationError }));
            }

            if (page < 1) page = 1;
            if (pageSize < 1 || pageSize > 100) pageSize = 20;

            try
            {
                var organizationId = User.GetOrganizationId();
                var userId = User.GetUserId();

                var result = await _chatService.SearchConversationsAsync(
                    query,
                    organizationId,
                    userId,
                    page,
                    pageSize,
                    cancellationToken);

                return Ok(ApiResponse<PagedResult<ChatConversationSummaryDto>>.Ok(result));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unexpected error while searching conversations with query '{Query}'", query);
                var error = new ApiError
                {
                    Code = "UNEXPECTED_ERROR",
                    Description = "An unexpected error occurred."
                };
                return StatusCode(500, ApiResponse<PagedResult<ChatConversationSummaryDto>>.Fail(
                    "Unexpected error.",
                    new List<ApiError> { error }));
            }
        }
        /// <summary>
        /// Mark a chat session as saved (persisted).
        /// </summary>
        [HttpPost("{sessionId:guid}/save")]
        public async Task<ActionResult<ApiResponse>> SaveConversation(
            Guid sessionId,
            CancellationToken cancellationToken)
        {
            try
            {
                var organizationId = User.GetOrganizationId();
                var userId = User.GetUserId();

                await _chatService.SaveConversationAsync(
                    sessionId,
                    organizationId,
                    userId,
                    cancellationToken);

                return Ok(ApiResponse.Ok("Conversation saved."));
            }
            catch (InvalidOperationException ex)
            {
                _logger.LogWarning("Session {SessionId} not found for save operation", sessionId);

                var error = new ApiError
                {
                    Code = "NOT_FOUND",
                    Description = ex.Message
                };

                return NotFound(ApiResponse.Fail("Session not found.", new List<ApiError> { error }));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unexpected error while saving conversation {SessionId}", sessionId);

                var error = new ApiError
                {
                    Code = "UNEXPECTED_ERROR",
                    Description = "An unexpected error occurred while saving the conversation."
                };

                return StatusCode(500, ApiResponse.Fail("Unexpected error.", new List<ApiError> { error }));
            }
        }
        /// <summary>
        /// Analyze a prompt and return writing suggestions.
        /// </summary>
        [HttpPost("analyze")]
        public async Task<ActionResult<ApiResponse<IReadOnlyList<PromptSuggestionDto>>>> AnalyzePrompt(
            [FromBody] AnalyzePromptRequest request,
            CancellationToken cancellationToken)
        {
            try
            {
                var orgId = User.GetOrganizationId();
                var userId = User.GetUserId();

                var suggestions = await _chatService.AnalyzePromptAsync(
                    orgId,
                    userId,
                    request,
                    cancellationToken);

                return Ok(ApiResponse<IReadOnlyList<PromptSuggestionDto>>.Ok(suggestions));
            }
            catch (InvalidOperationException ex)
            {
                _logger.LogWarning(ex, "Prompt analyze validation error");

                var error = new ApiError
                {
                    Code = "VALIDATION_ERROR",
                    Description = ex.Message
                };

                return BadRequest(ApiResponse<IReadOnlyList<PromptSuggestionDto>>.Fail(
                    "Failed to analyze prompt.",
                    new List<ApiError> { error }));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unexpected error while analyzing prompt");

                var error = new ApiError
                {
                    Code = "UNEXPECTED_ERROR",
                    Description = "An unexpected error occurred while analyzing the prompt."
                };

                return StatusCode(500, ApiResponse<IReadOnlyList<PromptSuggestionDto>>.Fail(
                    "Unexpected error.",
                    new List<ApiError> { error }));
            }
        }
        /// <summary>
        /// Download a chat session as a DOCX document.
        /// </summary>
        [HttpGet("{id:guid}/download/docx")]
        public async Task<IActionResult> DownloadDocx(Guid id, CancellationToken cancellationToken)
        {
            try
            {
                var orgId = User.GetOrganizationId();
                var userId = User.GetUserId();

                var (content, fileName, contentType) =
                    await _chatService.DownloadSessionAsDocxAsync(id, orgId, userId, cancellationToken);

                return File(content, contentType, fileName);
            }
            catch (InvalidOperationException ex)
            {
                _logger.LogWarning(ex, "Download session not found {SessionId}", id);

                return NotFound(ApiResponse.Fail("Session not found.", new List<ApiError>
                {
                    new ApiError { Code = "NOT_FOUND", Description = ex.Message }
                }));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unexpected error downloading session {SessionId}", id);

                return StatusCode(500, ApiResponse.Fail("Unexpected error.", new List<ApiError>
                {
                    new ApiError { Code = "UNEXPECTED_ERROR", Description = "Failed to generate DOCX file." }
                }));
            }
        }
        [HttpPost("refine-query")]
        public async Task<ActionResult<ApiResponse<string>>> RefineQuery([FromBody] RefineQueryRequest request, CancellationToken cancellationToken)
        {
            if (string.IsNullOrWhiteSpace(request.DraftQuery))
            {
                var error = new ApiError {
                    Code = "VALIDATION_ERROR",
                    Description = "Draft query cannot be empty."
                };
                
                return BadRequest(ApiResponse<string>.Fail("Invalid refine query request.",
                new List<ApiError> { error }));
            }

            var result = await _chatService.RefineQueryAsync(request, cancellationToken);

            return Ok(new ApiResponse<string>
            {
                Data = result,
                Message = "Query refined successfully.",
                Success = true
            });
        }
    }
}
