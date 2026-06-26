using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using Cbrain.Application.Helpers;
using Cbrain.Application.Interfaces;
using Cbrain.DTOs.Common;
using Cbrain.DTOs.Frontend.Requests;

namespace Cbrain.SignalR
{
    [Authorize]
    public class CbrainChatHub : Hub
    {
        private readonly IChatService _chatService;
        private readonly ILogger<CbrainChatHub> _logger;

        public CbrainChatHub(IChatService chatService, ILogger<CbrainChatHub> logger)
        {
            _chatService = chatService;
            _logger = logger;
        }

        private static string Group(Guid sessionId) => $"session:{sessionId}";

        public async Task JoinSession(Guid sessionId)
        {
            await Groups.AddToGroupAsync(Context.ConnectionId, Group(sessionId));
            _logger.LogInformation("Client {Id} joined {Session}", Context.ConnectionId, sessionId);
        }

        public async Task LeaveSession(Guid sessionId)
        {
            await Groups.RemoveFromGroupAsync(Context.ConnectionId, Group(sessionId));
            _logger.LogInformation("Client {Id} left {Session}", Context.ConnectionId, sessionId);
        }

        static string ExtractSseData(string sseFrame)
        {
            var lines = sseFrame.Split('\n', StringSplitOptions.RemoveEmptyEntries);

            foreach (var line in lines)
            {
                if (line.StartsWith("data:", StringComparison.OrdinalIgnoreCase))
                {
                    return line["data:".Length..].Trim();
                }
            }

            return sseFrame.Trim();
        }
        public async Task StreamAssistant(SendMessageRequest request)
        {
            var cancellation =
                Context.ConnectionAborted;

            var orgId =
                Context.User!.GetOrganizationId();

            var userId =
                Context.User!.GetUserId();

            _logger.LogInformation(
                "StreamAssistant invoked | user={UserId} org={OrgId} session={SessionId}",
                userId,
                orgId,
                request.SessionId);

            Guid? initialSessionId =
                request.SessionId.HasValue &&
                request.SessionId.Value != Guid.Empty
                    ? request.SessionId.Value
                    : null;

            if (initialSessionId.HasValue)
            {
                _logger.LogInformation(
                    "Joining existing SignalR group | session={SessionId}",
                    initialSessionId.Value);

                await Groups.AddToGroupAsync(
                    Context.ConnectionId,
                    Group(initialSessionId.Value));
            }

            try
            {
                _logger.LogInformation(
                    "About to call ChatService.StreamMessage");

                await _chatService.StreamMessage(
                    request,
                    orgId,
                    userId,
                    async sseFrame =>
                    {
                        _logger.LogInformation(
                            "Received SSE chunk from ChatService");

                        if (!request.SessionId.HasValue ||
                            request.SessionId.Value == Guid.Empty)
                        {
                            _logger.LogWarning(
                                "SessionId missing during stream callback");

                            throw new InvalidOperationException(
                                "SessionId was not initialized during streaming.");
                        }

                        var sessionId =
                            request.SessionId.Value;

                        var group =
                            Group(sessionId);

                        if (!initialSessionId.HasValue)
                        {
                            initialSessionId =
                                sessionId;

                            _logger.LogInformation(
                                "Adding caller to newly created session group | session={SessionId}",
                                sessionId);

                            await Groups.AddToGroupAsync(
                                Context.ConnectionId,
                                group);

                            await Clients.Caller.SendAsync(
                                "SessionCreated",
                                new { sessionId },
                                cancellation);

                            _logger.LogInformation(
                                "SessionCreated event sent | session={SessionId}",
                                sessionId);
                        }

                        var payload =
                            ExtractSseData(sseFrame);

                        var dto =
                            new ChatStreamChunkDto
                            {
                                SessionId = sessionId,
                                Delta = payload,
                                IsFinalChunk = false
                            };

                        await Clients.Group(group)
                            .SendAsync(
                                "AssistantChunk",
                                dto,
                                cancellation);

                        _logger.LogInformation(
                            "AssistantChunk sent | session={SessionId}",
                            sessionId);
                    },
                    cancellation);

                _logger.LogInformation(
                    "ChatService.StreamMessage completed");

                if (!request.SessionId.HasValue ||
                    request.SessionId.Value == Guid.Empty)
                {
                    _logger.LogWarning(
                        "SessionId missing after streaming completed");

                    throw new InvalidOperationException(
                        "SessionId missing after streaming completed.");
                }

                var completed =
                    new ChatStreamCompletedDto
                    {
                        SessionId =
                            request.SessionId.Value,
                        Success = true,
                        Message =
                            "Streaming completed"
                    };

                await Clients.Group(
                        Group(request.SessionId.Value))
                    .SendAsync(
                        "AssistantStreamCompleted",
                        completed,
                        cancellation);

                _logger.LogInformation(
                    "AssistantStreamCompleted sent | session={SessionId}",
                    request.SessionId.Value);
            }
            catch (InvalidOperationException ex)
            {
                _logger.LogWarning(
                    ex,
                    "Validation error while streaming | user={UserId} org={OrgId} session={SessionId}",
                    userId,
                    orgId,
                    request.SessionId);

                var errorDto =
                    new ChatStreamErrorDto
                    {
                        SessionId =
                            request.SessionId ??
                            Guid.Empty,

                        ErrorCode =
                            "VALIDATION_ERROR",

                        Message =
                            ex.Message
                    };

                await Clients.Caller.SendAsync(
                    "AssistantStreamError",
                    errorDto,
                    cancellation);

                throw new HubException(
                    ex.ToString());   
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Streaming failed | user={UserId} org={OrgId} session={SessionId}",
                    userId,
                    orgId,
                    request.SessionId);

                var errorDto =
                    new ChatStreamErrorDto
                    {
                        SessionId =
                            request.SessionId ??
                            Guid.Empty,

                        ErrorCode =
                            "STREAM_FAILED",

                        Message =
                            ex.ToString()   
                    };

                await Clients.Caller.SendAsync(
                    "AssistantStreamError",
                    errorDto,
                    cancellation);

                throw new HubException(
                    ex.ToString());  
            }
        }

        public async Task<Guid> StartOrContinueSession(StartOrContinueSessionRequest request)
        {
            var cancellation = Context.ConnectionAborted;
            var orgId = Context.User!.GetOrganizationId();
            var userId = Context.User!.GetUserId();

            Guid sessionId;

            if (!request.SessionId.HasValue || request.SessionId == Guid.Empty)
            {
                var session = await _chatService.CreateSessionAsync(
                    orgId,
                    request.KnowledgeBaseId,
                    request.ProjectId,
                    userId,
                    request.Title,
                    cancellation);

                sessionId = session.Id;

                _logger.LogInformation(
                    "Created new chat session {SessionId} for org {OrgId} via hub",
                    sessionId,
                    orgId);
            }
            else
            {
                sessionId = request.SessionId.Value;

                try
                {
                    await _chatService.GetSessionWithMessagesAsync(
                        sessionId,
                        orgId,
                        userId,
                        lastNMessages: 0,
                        cancellationToken: cancellation);

                    _logger.LogInformation(
                        "Continuing existing chat session {SessionId} for org {OrgId} via hub",
                        sessionId,
                        orgId);
                }
                catch (InvalidOperationException ex)
                {
                    _logger.LogWarning(
                        ex,
                        "Failed to continue session {SessionId} for org {OrgId} - not found or invalid.",
                        sessionId,
                        orgId);

                    var errorDto = new ChatStreamErrorDto
                    {
                        SessionId = sessionId,
                        ErrorCode = "SESSION_NOT_FOUND",
                        Message = ex.Message
                    };

                    await Clients.Caller.SendAsync("StartOrContinueSessionError", errorDto, cancellation);
                    throw new HubException("Session not found or not accessible.");
                }
            }
            await Groups.AddToGroupAsync(Context.ConnectionId, Group(sessionId));

            return sessionId;
        }

        public async Task StreamRagAssistant(SendMessageRagRequest request)
        {
            var cancellation = Context.ConnectionAborted;
            var orgId = Context.User!.GetOrganizationId();
            var userId = Context.User!.GetUserId();

            _logger.LogInformation("StreamRagAssistant invoked by {UserId}", userId);

            Guid? initialSessionId =
                request.SessionId.HasValue && request.SessionId.Value != Guid.Empty
                    ? request.SessionId.Value
                    : null;

            if (initialSessionId.HasValue)
            {
                await Groups.AddToGroupAsync(Context.ConnectionId, Group(initialSessionId.Value));
            }

            try
            {
                await _chatService.StreamRagMessage(
                    request,
                    orgId,
                    userId,
                    async sseFrame =>
                    {
                        cancellation.ThrowIfCancellationRequested();

                        if (!request.SessionId.HasValue || request.SessionId.Value == Guid.Empty)
                            throw new InvalidOperationException("SessionId was not initialized during RAG streaming.");

                        var sessionId = request.SessionId.Value;
                        var group = Group(sessionId);

                        if (!initialSessionId.HasValue)
                        {
                            initialSessionId = sessionId;
                            await Groups.AddToGroupAsync(Context.ConnectionId, group);

                            await Clients.Caller.SendAsync("SessionCreated", new { sessionId }, cancellation);
                        }

                        var payload = ExtractSseData(sseFrame);

                        var dto = new ChatStreamChunkDto
                        {
                            SessionId = sessionId,
                            Delta = payload,
                            IsFinalChunk = false
                        };

                        await Clients.Group(group).SendAsync("RagAssistantChunk", dto, cancellation);
                    },
                    cancellation);

                if (!request.SessionId.HasValue || request.SessionId.Value == Guid.Empty)
                    throw new InvalidOperationException("SessionId missing after RAG streaming completed.");

                var completed = new ChatStreamCompletedDto
                {
                    SessionId = request.SessionId.Value,
                    Success = true,
                    Message = "RAG streaming completed"
                };

                await Clients.Group(Group(request.SessionId.Value))
                    .SendAsync("RagAssistantStreamCompleted", completed, cancellation);
            }
            catch (InvalidOperationException ex)
            {
                _logger.LogWarning(
                    ex,
                    "Validation error while RAG streaming via SignalR (org {OrgId}, user {UserId})",
                    orgId,
                    userId);

                var errorDto = new ChatStreamErrorDto
                {
                    SessionId = request.SessionId ?? Guid.Empty,
                    ErrorCode = "VALIDATION_ERROR",
                    Message = ex.Message
                };

                await Clients.Caller.SendAsync("RagAssistantStreamError", errorDto, cancellation);
                throw new HubException(ex.Message);
            }
            catch (OperationCanceledException)
            {
                _logger.LogInformation("RAG stream canceled by client {UserId}", userId);
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "RAG streaming failed for session {SessionId}, org {OrgId}, user {UserId}",
                    request.SessionId,
                    orgId,
                    userId);

                var errorDto = new ChatStreamErrorDto
                {
                    SessionId = request.SessionId ?? Guid.Empty,
                    ErrorCode = "STREAM_FAILED",
                    Message = ex.Message
                };

                await Clients.Caller.SendAsync("RagAssistantStreamError", errorDto, cancellation);
                throw new HubException("RAG streaming failed.");
            }
        }

        public async Task StreamReviewerAssistant(SendMessageReviewerRequest request)
        {
            var cancellation = Context.ConnectionAborted;
            var orgId = Context.User!.GetOrganizationId();
            var userId = Context.User!.GetUserId();

            _logger.LogInformation("StreamReviewerAssistant invoked by {UserId}", userId);

            Guid? initialSessionId =
                request.SessionId.HasValue && request.SessionId.Value != Guid.Empty
                    ? request.SessionId.Value
                    : null;

            if (initialSessionId.HasValue)
            {
                await Groups.AddToGroupAsync(Context.ConnectionId, Group(initialSessionId.Value));
            }

            try
            {
                await _chatService.StreamReviewerMessage(
                    request,
                    orgId,
                    userId,
                    async sseFrame =>
                    {
                        cancellation.ThrowIfCancellationRequested();

                        if (!request.SessionId.HasValue || request.SessionId.Value == Guid.Empty)
                            throw new InvalidOperationException("SessionId was not initialized during Reviewer streaming.");

                        var sessionId = request.SessionId.Value;
                        var group = Group(sessionId);

                        if (!initialSessionId.HasValue)
                        {
                            initialSessionId = sessionId;
                            await Groups.AddToGroupAsync(Context.ConnectionId, group);

                            await Clients.Caller.SendAsync("SessionCreated", new { sessionId }, cancellation);
                        }

                        var payload = ExtractSseData(sseFrame);

                        var dto = new ChatStreamChunkDto
                        {
                            SessionId = sessionId,
                            Delta = payload,
                            IsFinalChunk = false
                        };

                        await Clients.Group(group).SendAsync("ReviewerAssistantChunk", dto, cancellation);
                    },
                    cancellation);

                if (!request.SessionId.HasValue || request.SessionId.Value == Guid.Empty)
                    throw new InvalidOperationException("SessionId missing after Reviewer streaming completed.");

                var completed = new ChatStreamCompletedDto
                {
                    SessionId = request.SessionId.Value,
                    Success = true,
                    Message = "Reviewer streaming completed"
                };

                await Clients.Group(Group(request.SessionId.Value))
                    .SendAsync("ReviewerAssistantStreamCompleted", completed, cancellation);
            }
            catch (InvalidOperationException ex)
            {
                _logger.LogWarning(
                    ex,
                    "Validation error while Reviewer streaming via SignalR (org {OrgId}, user {UserId})",
                    orgId,
                    userId);

                var errorDto = new ChatStreamErrorDto
                {
                    SessionId = request.SessionId ?? Guid.Empty,
                    ErrorCode = "VALIDATION_ERROR",
                    Message = ex.Message
                };

                await Clients.Caller.SendAsync("ReviewerAssistantStreamError", errorDto, cancellation);
                throw new HubException(ex.Message);
            }
            catch (OperationCanceledException)
            {
                _logger.LogInformation("Reviewer stream canceled by client {UserId}", userId);
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Reviewer streaming failed for session {SessionId}, org {OrgId}, user {UserId}",
                    request.SessionId,
                    orgId,
                    userId);

                var errorDto = new ChatStreamErrorDto
                {
                    SessionId = request.SessionId ?? Guid.Empty,
                    ErrorCode = "STREAM_FAILED",
                    Message = ex.Message
                };

                await Clients.Caller.SendAsync("ReviewerAssistantStreamError", errorDto, cancellation);
                throw new HubException("Reviewer streaming failed.");
            }
        }
    }
}
