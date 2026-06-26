using Cbrain.Application.Helpers;
using Cbrain.Application.Config;
using Cbrain.Application.Interfaces;
using Cbrain.Domain.Entities;
using Cbrain.DTOs.Common;
using Cbrain.DTOs.Frontend.Requests;
using Cbrain.DTOs.Requests;
using Cbrain.DTOs.Python.Requests;
using Cbrain.Infrastructure.External.Python;
using Cbrain.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using System.Text;
using System.Text.Json;

namespace Cbrain.Application.Services
{
    public sealed class ChatService : IChatService
    {
        private readonly ApplicationDbContext _db;
        private readonly ILogger<ChatService> _logger;
        private readonly ISummaryService _summaryService;
        private readonly PythonAiClient _python;
        private readonly ILlmSelectionResolver _llmSelectionResolver;


        public ChatService(
            ApplicationDbContext db,
            ILogger<ChatService> logger,
            ISummaryService summaryService,
            PythonAiClient python,
            ILlmSelectionResolver llmSelectionResolver)
        {
            _db = db;
            _logger = logger;
            _summaryService = summaryService;
            _python = python;
            _llmSelectionResolver = llmSelectionResolver;
        }

        public async Task<ChatSessionDto> CreateSessionAsync(
         int organizationId,
         Guid? knowledgeBaseId,
         Guid? projectId,
         string userId,
         string? title,
         CancellationToken cancellationToken = default)
        {

            _logger.LogInformation(
                "Request to create chat session for user {UserId} in org {OrgId} with KB {KnowledgeBaseId} and Project {ProjectId}",
                userId, organizationId, knowledgeBaseId, projectId);

            if (knowledgeBaseId.HasValue)
            {
                var kbExists = await _db.KnowledgeBases.AnyAsync(k =>
                    k.Id == knowledgeBaseId.Value &&
                    k.OrganizationId == organizationId &&
                    !k.IsDeleted,
                    cancellationToken);

                if (!kbExists)
                {
                    _logger.LogWarning(
                        "Invalid knowledge base {KnowledgeBaseId} for org {OrgId} during session creation",
                        knowledgeBaseId, organizationId);

                    throw new InvalidOperationException("Knowledge base not found or invalid for this organization.");
                }
            }

            if (projectId.HasValue)
            {
                var projExists = await _db.Projects.AnyAsync(p =>
                    p.Id == projectId.Value &&
                    p.OrganizationId == organizationId &&
                    !p.IsDeleted,
                    cancellationToken);

                if (!projExists)
                {
                    _logger.LogWarning(
                        "Invalid project {ProjectId} for org {OrgId} during session creation",
                        projectId, organizationId);

                    throw new InvalidOperationException("Project not found or invalid for this organization.");
                }
            }

            var now = DateTime.UtcNow;
            var autoSave = await GetAutoSaveEnabledAsync(organizationId, userId, cancellationToken);
            var llmSelection = _llmSelectionResolver.ResolveForNewSession("chat", null);

            var session = new ChatSession
            {
                Id = Guid.NewGuid(),
                OrganizationId = organizationId,
                KnowledgeBaseId = knowledgeBaseId,
                ProjectId = projectId,
                UserId = userId,
                Mode = "chat",
                Title = string.IsNullOrWhiteSpace(title) ? $"Chat {now:yyyy-MM-dd HH:mm}" : title!.Trim(),
                LlmProvider = llmSelection.Provider,
                LlmModelKey = llmSelection.ModelKey,
                LlmDisplayName = llmSelection.DisplayName,
                CreatedAt = now,
                LastActivityAt = now,
                IsDeleted = false,
                IsSaved = autoSave
            };

            _db.ChatSessions.Add(session);
            await _db.SaveChangesAsync(cancellationToken);

            _logger.LogInformation(
               "Chat session {SessionId} created for user {UserId} in org {OrgId}",
               session.Id, userId, organizationId);

            return ToSessionDto(session);
        }


        public async Task<ChatMessageDto> AddUserMessageAsync(
            Guid sessionId,
            int organizationId,
            string userId,
            string content,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(content))
            {
                _logger.LogWarning("Attempted to add empty user message to session {SessionId}", sessionId);
                throw new ArgumentException("Message content cannot be empty.", nameof(content));
            }
            var session = await _db.ChatSessions
                .FirstOrDefaultAsync(s =>
                    s.Id == sessionId &&
                    s.OrganizationId == organizationId &&
                    s.UserId == userId &&
                    !s.IsDeleted,
                    cancellationToken);

            if (session is null) 
            {
                _logger.LogWarning("Chat session {SessionId} not found or inaccessible for user {UserId}", sessionId, userId);
                throw new InvalidOperationException(
                    "Chat session not found, deleted, or does not belong to this organization.");
            }
            var now = DateTime.UtcNow;

            var message = new ChatMessage
            {
                Id = Guid.NewGuid(),
                SessionId = session.Id,
                Role = ChatMessageRole.User.ToString().ToLowerInvariant(), 
                Content = content,
                UserId = userId,
                CreatedAt = now,
                IsDeleted = false,
            };

            _db.ChatMessages.Add(message);

            session.LastActivityAt = now;

            if (ChatTitleHelper.IsDefault(session.Title))
            {
                session.Title = ChatTitleHelper.BuildFromMessage(content);
            }

            await _db.SaveChangesAsync(cancellationToken);

            _logger.LogDebug(
                "User message {MessageId} added to chat session {SessionId}",
                message.Id, session.Id);

            return ToMessageDto(message);
        }

        public async Task<ChatMessageDto> AddAssistantMessageAsync(
            Guid sessionId,
            int organizationId,
            string content,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(content))
            {
                _logger.LogWarning("Attempted to add empty assistant message to session {SessionId}", sessionId);
                throw new ArgumentException("Message content cannot be empty.", nameof(content));
            }

            var session = await _db.ChatSessions
                .FirstOrDefaultAsync(s =>
                    s.Id == sessionId &&
                    s.OrganizationId == organizationId &&
                    !s.IsDeleted,
                    cancellationToken);

            if (session is null)
            {
                _logger.LogWarning("Chat session {SessionId} not found, deleted, or does not belong to this organization", sessionId);
                throw new InvalidOperationException(
                    "Chat session not found, deleted, or does not belong to this organization.");
            }

            var now = DateTime.UtcNow;

            var message = new ChatMessage
            {
                Id = Guid.NewGuid(),
                SessionId = session.Id,
                Role = ChatMessageRole.Assistant.ToString().ToLowerInvariant(), 
                Content = content,
                UserId = null,
                CreatedAt = now,
                IsDeleted = false
            };

            _db.ChatMessages.Add(message);

            session.LastActivityAt = now;
           
            await _db.SaveChangesAsync(cancellationToken);

            _logger.LogDebug(
                "Assistant message {MessageId} added to chat session {SessionId}",
                message.Id, session.Id);

            await _summaryService.UpdateSessionSummaryIfNeededAsync(
                session.Id,
                session.OrganizationId,
                session.UserId,
                cancellationToken);

            return ToMessageDto(message);
        }

        public async Task<ChatMessageDto> SubmitMessageFeedbackAsync(
            Guid messageId,
            Guid sessionId,
            int organizationId,
            string userId,
            SubmitChatMessageFeedbackRequest request,
            CancellationToken cancellationToken = default)
        {
            if (request is null)
            {
                throw new InvalidOperationException("Feedback payload is required.");
            }
            
            if (request.Rating is null && string.IsNullOrWhiteSpace(request.FeedbackComment))
            {
                _logger.LogWarning(
                    "Attempted to submit empty feedback for message {MessageId} in session {SessionId} by user {UserId}",
                    messageId, sessionId, userId);
                throw new ArgumentException(
                    "At least one of Rating or FeedbackComment must be provided.");
            }

            var sessionExists = await _db.ChatSessions
                .AsNoTracking()
                .AnyAsync(s =>
                    s.Id == sessionId &&
                    s.OrganizationId == organizationId &&
                    s.UserId == userId &&
                    !s.IsDeleted,
                    cancellationToken);

            if (!sessionExists)
            {
                _logger.LogWarning(
                    "Chat session {SessionId} not found or inaccessible for feedback submission by user {UserId}",
                    sessionId, userId);
                throw new KeyNotFoundException(
                    "Chat session not found or does not belong to this user.");
            }

            var message = await _db.ChatMessages
                .Include(m => m.Attachments)
                .ThenInclude(a => a.File)
                .FirstOrDefaultAsync(m =>
                    m.Id == messageId &&
                    m.SessionId == sessionId &&
                    !m.IsDeleted,
                    cancellationToken);

            if (message is null)
            {
                _logger.LogWarning(
                    "Chat message {MessageId} not found in session {SessionId} for feedback submission",
                    messageId, sessionId);
                throw new KeyNotFoundException(
                    "Chat message not found in the specified session.");
            }

            if (request.Rating is not null)
                message.Rating = request.Rating;

            if (request.FeedbackComment is not null)
                message.FeedbackComment = request.FeedbackComment;

            await _db.SaveChangesAsync(cancellationToken);

            _logger.LogInformation(
                "Message feedback submitted for message {MessageId} in session {SessionId} by user {UserId}",
                messageId, sessionId, userId);

            return ToMessageDto(message);
        }

        public async Task<ChatMessageDto> DeleteMessageFeedbackAsync(
            Guid messageId,
            Guid sessionId,
            int organizationId,
            string userId,
            CancellationToken cancellationToken = default)
        {
            var sessionExists = await _db.ChatSessions
                .AsNoTracking()
                .AnyAsync(s =>
                    s.Id == sessionId &&
                    s.OrganizationId == organizationId &&
                    s.UserId == userId &&
                    !s.IsDeleted,
                    cancellationToken);

            if (!sessionExists)
            {
                _logger.LogWarning(
                    "Chat session {SessionId} not found or inaccessible for message feedback deletion by user {UserId}",
                    sessionId, userId);
                throw new KeyNotFoundException(
                    "Chat session not found or does not belong to this user.");
            }

            var message = await _db.ChatMessages
                .Include(m => m.Attachments)
                .ThenInclude(a => a.File)
                .FirstOrDefaultAsync(m =>
                    m.Id == messageId &&
                    m.SessionId == sessionId &&
                    !m.IsDeleted,
                    cancellationToken);

            if (message is null)
            {
                _logger.LogWarning(
                    "Chat message {MessageId} not found in session {SessionId} for message feedback deletion",
                    messageId, sessionId);
                throw new KeyNotFoundException(
                    "Chat message not found in the specified session.");
            }

            message.Rating = null;
            message.FeedbackComment = null;

            await _db.SaveChangesAsync(cancellationToken);

            _logger.LogInformation(
                "Message feedback cleared for message {MessageId} in session {SessionId} by user {UserId}",
                messageId, sessionId, userId);

            return ToMessageDto(message);
        }

        public async Task<ChatSessionWithMessagesDto> GetSessionWithMessagesAsync(
            Guid sessionId,
            int organizationId,
            string userId,
            int? lastNMessages = null,
            CancellationToken cancellationToken = default)
        {
            var session = await _db.ChatSessions
            .FirstOrDefaultAsync(s =>
                s.Id == sessionId &&
                s.OrganizationId == organizationId &&
                s.UserId == userId &&
                !s.IsDeleted,
                cancellationToken);

            if (session is null)
            {
                _logger.LogWarning("Chat session {SessionId} not found for user {UserId}", sessionId, userId);
                throw new InvalidOperationException(
                    "Chat session not found, deleted, or does not belong to this organization.");
            }

            var query = _db.ChatMessages
                .Where(m =>
                    m.SessionId == sessionId &&
                    !m.IsDeleted)
                .Include(m => m.Attachments)
                    .ThenInclude(a => a.File)
                .OrderBy(m => m.CreatedAt);

            if (lastNMessages.HasValue)
            {
                query = query
                    .OrderByDescending(m => m.CreatedAt)
                    .Take(lastNMessages.Value)
                    .OrderBy(m => m.CreatedAt);
            }

            var messages = await query.ToListAsync(cancellationToken);

            _logger.LogDebug(
                "Returning session {SessionId} with {MessageCount} messages",
                sessionId, messages.Count);

            return new ChatSessionWithMessagesDto
            {
                Session = ToSessionDto(session),
                Messages = messages.Select(ToMessageDto).ToList()
            };
        }

        public async Task<PagedResult<ChatSessionSummaryDto>> GetSessionsAsync(
            int organizationId,
            int pageNumber = 1,
            int pageSize = 20,
            string? search = null,
            Guid? knowledgeBaseId = null,
            string? modelProvider = null,
            CancellationToken cancellationToken = default)
        {
            var query = _db.ChatSessions
                .Where(s => s.OrganizationId == organizationId && !s.IsDeleted && s.IsSaved);

            if (!string.IsNullOrWhiteSpace(search))
            {
                query = query.Where(s =>
                    (s.Title != null && s.Title.Contains(search)) ||
                    s.UserId.Contains(search));

            }

            if (knowledgeBaseId.HasValue) 
            { 
                query = query.Where(s => s.KnowledgeBaseId == knowledgeBaseId.Value);
            }

            if (!string.IsNullOrWhiteSpace(modelProvider))
            {
                var provider = modelProvider.Trim();
                query = query.Where(s => s.LlmProvider == provider);
            }

            var total = await query.CountAsync(cancellationToken);

            var items = await query
                .OrderByDescending(s => s.LastActivityAt)
                .Skip((pageNumber - 1) * pageSize)
                .Take(pageSize)
                .Select(s => new ChatSessionSummaryDto
                {
                    Id = s.Id,
                    OrganizationId = s.OrganizationId,
                    KnowledgeBaseId = s.KnowledgeBaseId,
                    ProjectId = s.ProjectId,
                    Title = s.Title,
                    Mode = s.Mode,
                    LlmProvider = s.LlmProvider,
                    LlmModelKey = s.LlmModelKey,
                    LlmDisplayName = s.LlmDisplayName,
                    CreatedAt = s.CreatedAt,
                    LastActivityAt = s.LastActivityAt
                })
                .ToListAsync(cancellationToken);

            _logger.LogDebug(
                "Returning {Count}/{Total} sessions for org {OrgId} (page {Page})",
                items.Count, total, organizationId, pageNumber);

            return new PagedResult<ChatSessionSummaryDto>
            {
                Items = items,
                PageNumber = pageNumber,
                PageSize = pageSize,
                TotalCount = total
            };
        }

        public async Task<IReadOnlyList<ChatSessionSummaryDto>> GetSessionsForUserAsync(
            int organizationId,
            string userId,
            CancellationToken cancellationToken = default)
        {
            var sessions = await _db.ChatSessions
                .Where(s =>
                    s.OrganizationId == organizationId &&
                    s.UserId == userId &&
                    !s.IsDeleted && s.IsSaved)
                .OrderByDescending(s => s.LastActivityAt)
                .ToListAsync(cancellationToken);

            _logger.LogDebug(
                "Returning {Count} saved sessions for user {UserId} in org {OrgId}",
                sessions.Count, userId, organizationId);

            return sessions.Select(ToSessionSummaryDto).ToList();
        }

        public async Task SoftDeleteSessionAsync(
            Guid sessionId,
            int organizationId,
            string requestedByUserId,
            CancellationToken cancellationToken = default)
        {
            var session = await _db.ChatSessions
                .FirstOrDefaultAsync(s =>
                    s.Id == sessionId &&
                    s.OrganizationId == organizationId,
                    cancellationToken);

            if (session is null || session.IsDeleted)
            {
                _logger.LogWarning("Session {SessionId} already deleted or not found", sessionId);
                return;
            }

            session.IsDeleted = true;
            session.LastActivityAt = DateTime.UtcNow;

            var messages = await _db.ChatMessages
                .Where(m =>
                    m.SessionId == sessionId &&
                    !m.IsDeleted)
                .ToListAsync(cancellationToken);

            foreach (var m in messages)
            {
                m.IsDeleted = true;
            }

            await _db.SaveChangesAsync(cancellationToken);

            _logger.LogInformation(
                "Soft-deleted chat session {SessionId} in org {OrgId} by user {UserId}",
                sessionId, organizationId, requestedByUserId);
        }

        public async Task<ChatMessageDto> AddFileAttachmentMessageAsync(
            Guid sessionId,
            int organizationId,
            string userId,
            List<Guid> fileIds,
            string? comment,
            CancellationToken cancellationToken = default)
        {
            _logger.LogInformation(
                "Adding file attachment message for session {SessionId} by user {UserId}",
                sessionId, userId);

            var session = await _db.ChatSessions
                .FirstOrDefaultAsync(s =>
                    s.Id == sessionId &&
                    s.OrganizationId == organizationId &&
                    !s.IsDeleted,
                    cancellationToken);

            if (session is null)
            {
                _logger.LogWarning("Attempted to add file attachment to a session that is not found or invalid");
                throw new InvalidOperationException("Chat session not found or invalid.");
            }

            // Validate files exist
            var files = await _db.FileMetadata
            .Where(f => fileIds.Contains(f.Id) &&
                        f.OrganizationId == organizationId &&
                        !f.IsDeleted)
            .ToListAsync(cancellationToken);


            if (files.Count != fileIds.Count)
            {
                _logger.LogWarning("Attempted to add one or more files that do not exist to session {SessionId}", sessionId);
                throw new InvalidOperationException("One or more files do not exist.");
            }

            var now = DateTime.UtcNow;

            var message = new ChatMessage
            {
                Id = Guid.NewGuid(),
                SessionId = sessionId,
                UserId = userId,
                Role = "user",
                Content = comment ?? "",
                CreatedAt = now,
                IsDeleted = false
            };

            // Add attachments
            foreach (var f in files)
            {
                message.Attachments.Add(new ChatMessageAttachment
                {
                    Id = Guid.NewGuid(),
                    ChatMessageId = message.Id,
                    FileId = f.Id
                });
            }

            _db.ChatMessages.Add(message);

            session.LastActivityAt = now;
            await _db.SaveChangesAsync(cancellationToken); 
            _logger.LogInformation(
                "File attachment message added to session {SessionId} by user {UserId} with {AttachmentCount} attachments",
                sessionId, userId, message.Attachments.Count);

            return ToMessageDto(message);
        }
        public async Task StreamMessage(
            SendMessageRequest req,
            int organizationId,
            string userId,
            Func<string, Task> onChunk,
            CancellationToken cancellationToken = default)
        {
            _logger.LogInformation(
                "Starting stream for user {UserId} in org {OrgId}, session {SessionId}",
                userId, organizationId, req.SessionId);

            var isNewSession = req.SessionId is null;
            var llmSelection = await ResolveLlmSelectionAsync(
                "chat",
                req.SessionId,
                organizationId,
                userId,
                req.LlmSelection,
                cancellationToken);
            var sessionId = await ResolveSessionAsync(req, organizationId, userId, llmSelection, cancellationToken);

            string hypothesis;
            string? feedback = null;
            Dictionary<string, object>? context = null;

            if (isNewSession)
            {
                hypothesis = req.Message;
            }
            else
            {
                (hypothesis, feedback, context) = await BuildContinuationContextAsync(sessionId, req.Message, cancellationToken);
            }

            var (datasetPaths, fileMetas) = await ResolveDatasetPathsAsync(req, sessionId, organizationId, cancellationToken);

            _logger.LogInformation("Calling Python | datasets={Datasets}", string.Join(",", datasetPaths));

            var assistantText = await StreamFromPythonAsync(hypothesis, datasetPaths, userId, req.AsyncExecution, feedback, context, llmSelection, onChunk, cancellationToken);

            _logger.LogInformation("Python returned response");

            await PersistMessagesAsync(req, sessionId, userId, organizationId, assistantText, fileMetas, cancellationToken);
        }
        private async Task<Guid> ResolveSessionAsync(
            SendMessageRequest req,
            int organizationId,
            string userId,
            ResolvedLlmSelection llmSelection,
            CancellationToken cancellationToken)
        {
            if (req.SessionId is null)
            {
                _logger.LogInformation(
                    "No sessionId provided, creating new session for user {UserId} in org {OrgId}",
                    userId, organizationId);

                var newSession = new ChatSession
                {
                    Id = Guid.NewGuid(),
                    OrganizationId = organizationId,
                    UserId = userId,
                    Mode = "chat",
                    Title = ChatTitleHelper.BuildFromMessage(req.Message),
                    LlmProvider = llmSelection.Provider,
                    LlmModelKey = llmSelection.ModelKey,
                    LlmDisplayName = llmSelection.DisplayName,
                    CreatedAt = DateTime.UtcNow,
                    LastActivityAt = DateTime.UtcNow,
                    IsSaved = true,
                    IsDeleted = false,
                };

                _db.ChatSessions.Add(newSession);
                await _db.SaveChangesAsync(cancellationToken);

                _logger.LogInformation(
                    "Created new session {SessionId} for user {UserId} in org {OrgId}",
                    newSession.Id, userId, organizationId);

                req.SessionId = newSession.Id;
                return newSession.Id;
            }

            _logger.LogInformation(
                "Continuing existing session {SessionId} for user {UserId} in org {OrgId}",
                req.SessionId, userId, organizationId);

            var exists = await _db.ChatSessions
                .AsNoTracking()
                .AnyAsync(x =>
                    x.Id == req.SessionId &&
                    x.OrganizationId == organizationId &&
                    x.UserId == userId &&
                    !x.IsDeleted,
                    cancellationToken);

            if (!exists)
            {
                _logger.LogWarning(
                    "Session {SessionId} not found or not accessible for user {UserId} in org {OrgId}",
                    req.SessionId, userId, organizationId);
                throw new Exception("Session not found.");
            }

            return req.SessionId.Value;
        }

        private async Task<ResolvedLlmSelection> ResolveLlmSelectionAsync(
            string mode,
            Guid? sessionId,
            int organizationId,
            string userId,
            LlmSelectionRequest? requestedSelection,
            CancellationToken cancellationToken)
        {
            if (sessionId is null)
                return _llmSelectionResolver.ResolveForNewSession(mode, requestedSelection);

            var persisted = await _db.ChatSessions
                .AsNoTracking()
                .Where(x =>
                    x.Id == sessionId &&
                    x.OrganizationId == organizationId &&
                    x.UserId == userId &&
                    !x.IsDeleted)
                .Select(x => new
                {
                    x.LlmProvider,
                    x.LlmModelKey,
                    x.LlmDisplayName
                })
                .FirstOrDefaultAsync(cancellationToken);

            if (persisted is null)
                throw new InvalidOperationException("Session not found.");

            var resolved = _llmSelectionResolver.ResolveForExistingSession(
                mode,
                persisted.LlmProvider,
                persisted.LlmModelKey,
                persisted.LlmDisplayName,
                requestedSelection);

            if (!string.Equals(persisted.LlmProvider, resolved.Provider, StringComparison.Ordinal) ||
                !string.Equals(persisted.LlmModelKey, resolved.ModelKey, StringComparison.Ordinal) ||
                !string.Equals(persisted.LlmDisplayName, resolved.DisplayName, StringComparison.Ordinal))
            {
                var session = new ChatSession { Id = sessionId.Value };
                _db.ChatSessions.Attach(session);

                session.LlmProvider = resolved.Provider;
                session.LlmModelKey = resolved.ModelKey;
                session.LlmDisplayName = resolved.DisplayName;

                _db.Entry(session).Property(x => x.LlmProvider).IsModified = true;
                _db.Entry(session).Property(x => x.LlmModelKey).IsModified = true;
                _db.Entry(session).Property(x => x.LlmDisplayName).IsModified = true;

                await _db.SaveChangesAsync(cancellationToken);
            }

            return resolved;
        }

        private async Task<(string Hypothesis, string? Feedback, Dictionary<string, object>? Context)> BuildContinuationContextAsync(
             Guid sessionId,
             string currentMessage,
             CancellationToken cancellationToken)
        {
            _logger.LogInformation(
                "Building continuation context for session {SessionId}",
                sessionId);

            const int maxHistoryMessages = 20;


            // Get the original hypothesis (very first user message in session)
            var originalHypothesis = await _db.ChatMessages
                .AsNoTracking()
                .Where(m => m.SessionId == sessionId && !m.IsDeleted && m.Role == "user" && !string.IsNullOrWhiteSpace(m.Content))
                .OrderBy(m => m.CreatedAt)
                .Select(m => m.Content)
                .FirstOrDefaultAsync(cancellationToken);

            var history = await _db.ChatMessages
                .AsNoTracking()
                .Where(m => m.SessionId == sessionId && !m.IsDeleted)
                .OrderByDescending(m => m.CreatedAt)
                .Take(maxHistoryMessages)
                .OrderBy(m => m.CreatedAt)
                .Select(m => new { m.Role, m.Content })
                .ToListAsync(cancellationToken);

            _logger.LogInformation(
                "Loaded {MessageCount} history messages for session {SessionId}",
                history.Count, sessionId);


            // feedback = what the user just typed now
            var hasPriorHypothesis = !string.IsNullOrWhiteSpace(originalHypothesis);
            var hypothesis = hasPriorHypothesis ? originalHypothesis!.Trim() : currentMessage;
            var feedback = hasPriorHypothesis ? currentMessage : null;

            _logger.LogDebug(
                "Continuation context for session {SessionId} — hypothesis length {HypothesisLength}, feedback length {FeedbackLength}",
                sessionId, hypothesis.Length, feedback?.Length ?? 0);

            var assistantEvents = history
                .Where(m => m.Role == "assistant")
                .SelectMany(m => ParseSseFramesToEvents(m.Content))
                .ToList<object>();

            _logger.LogInformation(
                "Parsed {EventCount} assistant events from history for session {SessionId}",
                assistantEvents.Count, sessionId);

            var context = assistantEvents.Count > 0
                ? new Dictionary<string, object> { ["events"] = assistantEvents }
                : null;

            return (hypothesis, feedback, context);
        }
        private async Task<(List<string> DatasetPaths, List<FileMetadata> FileMetas)> ResolveDatasetPathsAsync(
            SendMessageRequest req,
            Guid sessionId,
            int organizationId,
            CancellationToken cancellationToken)
        {
            var fileMetas = new List<FileMetadata>();
            var datasetPaths = new List<string>();

            if (req.AttachmentFileIds is { Count: > 0 })
            {
                _logger.LogInformation(
                    "Resolving {Count} attachment(s) for session {SessionId}",
                    req.AttachmentFileIds.Count, sessionId);

                fileMetas = await _db.FileMetadata
                    .AsNoTracking()
                    .Where(f =>
                        req.AttachmentFileIds.Contains(f.Id) &&
                        f.OrganizationId == organizationId &&
                        !f.IsDeleted)
                    .ToListAsync(cancellationToken);

                if (fileMetas.Count != req.AttachmentFileIds.Count)
                {
                    _logger.LogWarning(
                        "Attachment mismatch for session {SessionId} — requested {Requested}, found {Found}",
                        sessionId, req.AttachmentFileIds.Count, fileMetas.Count);
                    throw new InvalidOperationException("One or more attachment files are invalid or not accessible.");
                }

                datasetPaths = fileMetas
                    .Select(f => f.BlobUrl)
                    .Where(u => !string.IsNullOrWhiteSpace(u))
                    .Select(u => u!.Trim().Trim('"'))
                    .ToList();

                if (datasetPaths.Count != fileMetas.Count)
                {
                    _logger.LogWarning(
                        "One or more attachments are missing BlobUrl for session {SessionId}: requested {Requested}, resolved {Resolved}",
                        sessionId, fileMetas.Count, datasetPaths.Count);
                    throw new InvalidOperationException("One or more uploaded files are missing BlobUrl.");
                }

                _logger.LogInformation(
                    "Resolved {Count} dataset path(s) for session {SessionId}, persisting to session",
                    datasetPaths.Count, sessionId);

                await _db.ChatSessions
                    .Where(x => x.Id == sessionId)
                    .ExecuteUpdateAsync(
                        s => s.SetProperty(x => x.DatasetPaths, datasetPaths),
                        cancellationToken);

                return (datasetPaths, fileMetas);
            }

            _logger.LogInformation(
                "No new attachments provided for session {SessionId} — loading saved dataset paths",
                sessionId);

            var savedPaths = await _db.ChatSessions
                .AsNoTracking()
                .Where(x => x.Id == sessionId)
                .Select(x => x.DatasetPaths)
                .FirstOrDefaultAsync(cancellationToken);

            if (savedPaths is { Count: > 0 })
            {
                _logger.LogInformation(
                    "Found {Count} saved dataset path(s) for session {SessionId}",
                    savedPaths.Count, sessionId);
                datasetPaths = savedPaths;
            }
            else
            {
                _logger.LogWarning(
                    "No saved dataset paths found for session {SessionId} — proceeding without dataset",
                    sessionId);
            }

            return (datasetPaths, fileMetas);
        }
        private async Task<string> StreamFromPythonAsync(
            string hypothesis,        
            List<string> datasetPaths,
            string userId,
            bool asyncExecution,      
            string? feedback,
            Dictionary<string, object>? context,
            ResolvedLlmSelection llmSelection,
            Func<string, Task> onChunk,
            CancellationToken cancellationToken)
        {
            _logger.LogInformation(
                "Sending request to Python for user {UserId}, datasetPaths: {DatasetCount}, hasFeedback: {HasFeedback}, hasContext: {HasContext}",
                userId, datasetPaths.Count, feedback is not null, context is not null);

            var pythonRequest = new HypothesisTestRequestDto
            {
                Hypothesis = hypothesis,
                DatasetPaths = datasetPaths,
                UserId = userId,
                AsyncExecution = asyncExecution,
                Feedback = feedback,
                Context = context,
                LlmSelection = llmSelection.ToPythonDto()
            };

            var assistantBuilder = new StringBuilder();
            var chunkCount = 0;

            await _python.StreamHypothesisTest(
                pythonRequest,
                async sseFrame =>
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    assistantBuilder.Append(sseFrame);
                    chunkCount++;
                    await onChunk(sseFrame);
                },
                cancellationToken);

            _logger.LogInformation(
                "Python stream completed for user {UserId}, received {ChunkCount} chunks, total length {Length} chars",
                userId, chunkCount, assistantBuilder.Length);

            return assistantBuilder.ToString();
        }
        private async Task PersistMessagesAsync(
            SendMessageRequest req,
            Guid sessionId,
            string userId,
            int organizationId,
            string assistantText,
            List<FileMetadata> fileMetas,
            CancellationToken cancellationToken)
        {
            _logger.LogInformation(
                "Persisting messages for session {SessionId}, user {UserId}, attachments {AttachmentCount}",
                sessionId, userId, fileMetas.Count);

            var now = DateTime.UtcNow;

            var userMessage = new ChatMessage
            {
                Id = Guid.NewGuid(),
                SessionId = sessionId,
                Role = "user",
                UserId = userId,
                Content = req.Message,
                CreatedAt = now,
                IsSummarized = false
            };

            foreach (var f in fileMetas)
            {
                userMessage.Attachments.Add(new ChatMessageAttachment
                {
                    Id = Guid.NewGuid(),
                    ChatMessageId = userMessage.Id,
                    FileId = f.Id
                });
            }

            var assistantMessage = new ChatMessage
            {
                Id = Guid.NewGuid(),
                SessionId = sessionId,
                Role = "assistant",
                Content = assistantText,
                CreatedAt = now,
                IsSummarized = false
            };

            _db.ChatMessages.AddRange(userMessage, assistantMessage);

            await _db.ChatSessions
                .Where(x => x.Id == sessionId)
                .ExecuteUpdateAsync(
                    s => s.SetProperty(x => x.LastActivityAt, now),
                    cancellationToken);

            await _db.SaveChangesAsync(cancellationToken);

            _logger.LogInformation(
                "Messages persisted for session {SessionId}, triggering summary update",
                sessionId);

            await _summaryService.UpdateSessionSummaryIfNeededAsync(
                sessionId,
                organizationId,
                userId,
                CancellationToken.None);

            _logger.LogInformation(
                "Summary update completed for session {SessionId}",
                sessionId);
        }
        public async Task StreamRagMessage(
            SendMessageRagRequest req,
            int organizationId,
            string userId,
            Func<string, Task> onChunk,
            CancellationToken cancellationToken = default)
        {
            _logger.LogInformation(
                "Starting stream for user {UserId} in org {OrgId}, session {SessionId} (RAG Mode)",
                userId, organizationId, req.SessionId);

            Guid sessionId;
            var llmSelection = await ResolveLlmSelectionAsync(
                "rag",
                req.SessionId,
                organizationId,
                userId,
                req.LlmSelection,
                cancellationToken);

            _logger.LogInformation(
                "Resolved RAG LLM selection for requested session {SessionId}, isNewSession {IsNewSession}, mode {Mode}, provider {Provider}, modelKey {ModelKey}, displayName {DisplayName}",
                req.SessionId,
                req.SessionId is null,
                llmSelection.Mode,
                llmSelection.Provider,
                llmSelection.ModelKey,
                llmSelection.DisplayName);

            if (req.SessionId is null)
            {
                var newSession = new ChatSession
                {
                    Id = Guid.NewGuid(),
                    OrganizationId = organizationId,
                    UserId = userId,
                    Mode = "rag",
                    Title = ChatTitleHelper.BuildFromMessage(req.Message),
                    LlmProvider = llmSelection.Provider,
                    LlmModelKey = llmSelection.ModelKey,
                    LlmDisplayName = llmSelection.DisplayName,
                    CreatedAt = DateTime.UtcNow,
                    LastActivityAt = DateTime.UtcNow,
                    IsSaved = true,
                    IsDeleted = false,
                };

                _db.ChatSessions.Add(newSession);
                await _db.SaveChangesAsync(cancellationToken);

                sessionId = newSession.Id;
                req.SessionId = sessionId;

            }
            else
            {
                 var exists = await _db.ChatSessions
                     .AsNoTracking()
                     .AnyAsync(x =>
                         x.Id == req.SessionId &&
                         x.OrganizationId == organizationId &&
                         x.UserId == userId &&
                         !x.IsDeleted,
                         cancellationToken);

                 if (!exists)
                     throw new InvalidOperationException("Session not found.");

                sessionId = req.SessionId.Value;

                var current = await _db.ChatSessions
                    .AsNoTracking()
                    .Where(s => s.Id == sessionId && s.OrganizationId == organizationId && !s.IsDeleted)
                    .Select(s => new
                    {
                        s.Title,
                        HasAnyUserMsg = _db.ChatMessages.Any(m =>
                            m.SessionId == s.Id &&
                            !m.IsDeleted &&
                            m.UserId == userId)
                    })
                    .FirstAsync(cancellationToken);
            }

            var (datasetPaths, fileMetas) = await ResolveRagDatasetPathsAsync(
                req,
                sessionId,
                organizationId,
                cancellationToken);

            _logger.LogInformation(
                "Resolved RAG attachments for session {SessionId}, user {UserId}, org {OrgId}: attachments {AttachmentCount}, dataset paths {DatasetPathCount}",
                sessionId,
                userId,
                organizationId,
                fileMetas.Count,
                datasetPaths.Count);

            var pythonRequest = new RagStreamRequestDto
            {
                Question = req.Message,
                UserId = userId,
                AsyncExecution = req.AsyncExecution,
                DatasetPaths = datasetPaths,
                LlmSelection = llmSelection.ToPythonDto()
            };

            var assistantBuilder = new StringBuilder();

            await _python.StreamRagV5(
                pythonRequest,
                async sseFrame =>
                {
                    cancellationToken.ThrowIfCancellationRequested();

                    assistantBuilder.Append(sseFrame);

                    await onChunk(sseFrame);
                },
                cancellationToken);

            var assistantText = assistantBuilder.ToString();
            var now = DateTime.UtcNow;

            var userMessage = new ChatMessage
            {
                Id = Guid.NewGuid(),
                SessionId = sessionId,
                Role = "user",
                UserId = userId,
                Content = req.Message,
                CreatedAt = now,
                IsSummarized = false
            };

            foreach (var f in fileMetas)
            {
                userMessage.Attachments.Add(new ChatMessageAttachment
                {
                    Id = Guid.NewGuid(),
                    ChatMessageId = userMessage.Id,
                    FileId = f.Id
                });
            }

            var assistantMessage = new ChatMessage
            {
                Id = Guid.NewGuid(),
                SessionId = sessionId,
                Role = "assistant",
                Content = assistantText,
                CreatedAt = now,
                IsSummarized = false
            };

            _db.ChatMessages.AddRange(userMessage, assistantMessage);

            var session = await _db.ChatSessions
                .FirstOrDefaultAsync(x => x.Id == sessionId, cancellationToken);

            if (session is not null)
                session.LastActivityAt = now;

            await _db.SaveChangesAsync(cancellationToken);

            await _summaryService.UpdateSessionSummaryIfNeededAsync(
                sessionId,
                organizationId,
                userId,
                CancellationToken.None);
        }

        private async Task<(List<string> DatasetPaths, List<FileMetadata> FileMetas)> ResolveRagDatasetPathsAsync(
            SendMessageRagRequest req,
            Guid sessionId,
            int organizationId,
            CancellationToken cancellationToken)
        {
            var fileMetas = new List<FileMetadata>();
            var datasetPaths = new List<string>();

            if (req.AttachmentFileIds is { Count: > 0 })
            {
                _logger.LogInformation(
                    "Resolving {Count} RAG attachment(s) for session {SessionId}, org {OrgId}",
                    req.AttachmentFileIds.Count,
                    sessionId,
                    organizationId);

                fileMetas = await _db.FileMetadata
                    .AsNoTracking()
                    .Where(f =>
                        req.AttachmentFileIds.Contains(f.Id) &&
                        f.OrganizationId == organizationId &&
                        !f.IsDeleted)
                    .ToListAsync(cancellationToken);

                if (fileMetas.Count != req.AttachmentFileIds.Count)
                {
                    _logger.LogWarning(
                        "RAG attachment mismatch for session {SessionId} - requested {Requested}, found {Found}",
                        sessionId,
                        req.AttachmentFileIds.Count,
                        fileMetas.Count);
                    throw new InvalidOperationException("One or more attachment files are invalid or not accessible.");
                }

                datasetPaths = fileMetas
                    .Select(f => f.BlobUrl)
                    .Where(u => !string.IsNullOrWhiteSpace(u))
                    .Select(u => u!.Trim().Trim('"'))
                    .ToList();

                if (datasetPaths.Count != fileMetas.Count)
                {
                    _logger.LogWarning(
                        "One or more RAG attachments are missing BlobUrl for session {SessionId}: requested {Requested}, resolved {Resolved}",
                        sessionId,
                        fileMetas.Count,
                        datasetPaths.Count);
                    throw new InvalidOperationException("One or more uploaded files are missing BlobUrl.");
                }

                var session = await _db.ChatSessions
                    .FirstOrDefaultAsync(x => x.Id == sessionId, cancellationToken);

                if (session is null)
                    throw new InvalidOperationException("Session not found.");

                session.DatasetPaths = datasetPaths;
                await _db.SaveChangesAsync(cancellationToken);

                return (datasetPaths, fileMetas);
            }

            var savedPaths = await _db.ChatSessions
                .AsNoTracking()
                .Where(x => x.Id == sessionId)
                .Select(x => x.DatasetPaths)
                .FirstOrDefaultAsync(cancellationToken);

            if (savedPaths is { Count: > 0 })
            {
                _logger.LogInformation(
                    "Reusing {Count} saved RAG dataset path(s) for session {SessionId}",
                    savedPaths.Count,
                    sessionId);
                datasetPaths = savedPaths;
            }
            else
            {
                _logger.LogInformation(
                    "No RAG attachments or saved dataset paths for session {SessionId}",
                    sessionId);
            }

            return (datasetPaths, fileMetas);
        }

        public async Task StreamReviewerMessage(
            SendMessageReviewerRequest req,
            int organizationId,
            string userId,
            Func<string, Task> onChunk,
            CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(req);

            _logger.LogInformation(
                "Starting stream for user {UserId} in org {OrgId}, session {SessionId} (Reviewer Mode)",
                userId, organizationId, req.SessionId);

            Guid sessionId;
            var llmSelection = await ResolveLlmSelectionAsync(
                "reviewer",
                req.SessionId,
                organizationId,
                userId,
                req.LlmSelection,
                cancellationToken);

            if (req.SessionId is null)
            {
                var newSession = new ChatSession
                {
                    Id = Guid.NewGuid(),
                    OrganizationId = organizationId,
                    UserId = userId,
                    Mode = "reviewer",
                    Title = ChatTitleHelper.BuildFromMessage(req.Message),
                    LlmProvider = llmSelection.Provider,
                    LlmModelKey = llmSelection.ModelKey,
                    LlmDisplayName = llmSelection.DisplayName,
                    CreatedAt = DateTime.UtcNow,
                    LastActivityAt = DateTime.UtcNow,
                    IsSaved = true,
                    IsDeleted = false,
                };

                _db.ChatSessions.Add(newSession);
                await _db.SaveChangesAsync(cancellationToken);

                sessionId = newSession.Id;
                req.SessionId = sessionId;
            }
            else
            {
                var exists = await _db.ChatSessions
                    .AsNoTracking()
                    .AnyAsync(x =>
                        x.Id == req.SessionId &&
                        x.OrganizationId == organizationId &&
                        x.UserId == userId &&
                        !x.IsDeleted,
                        cancellationToken);

                if (!exists)
                    throw new InvalidOperationException("Session not found.");

                sessionId = req.SessionId.Value;
            }

            var (datasetPaths, fileMetas) = await ResolveReviewerDatasetPathsAsync(
                req,
                sessionId,
                organizationId,
                cancellationToken);

            if (datasetPaths.Count == 0)
                throw new InvalidOperationException("At least one reviewer dataset file is required.");

            var previousReviews = await BuildReviewerPreviousReviewsAsync(sessionId, cancellationToken);

            var feedback = !string.IsNullOrWhiteSpace(req.Feedback)
                ? req.Feedback.Trim()
                : (req.Message ?? string.Empty).Trim();

            var reviewParameters = ReviewerParameterCatalog.Resolve(req.ReviewParameters);
            var pythonRequest = new ReviewerStreamRequestDto
            {
                DatasetPaths = datasetPaths,
                UserId = userId,
                AsyncExecution = req.AsyncExecution,
                Feedback = feedback,
                PreviousReviews = previousReviews,
                LlmSelection = llmSelection.ToPythonDto(),
                ReviewParameters = reviewParameters
            };

            var assistantBuilder = new StringBuilder();

            await _python.StreamReviewerThree(
                pythonRequest,
                async sseFrame =>
                {
                    cancellationToken.ThrowIfCancellationRequested();

                    assistantBuilder.Append(sseFrame);

                    await onChunk(sseFrame);
                },
                cancellationToken);

            var assistantText = assistantBuilder.ToString();
            var now = DateTime.UtcNow;
            var userContent = string.IsNullOrWhiteSpace(req.Message) ? feedback : req.Message;

            var userMessage = new ChatMessage
            {
                Id = Guid.NewGuid(),
                SessionId = sessionId,
                Role = "user",
                UserId = userId,
                Content = userContent,
                CreatedAt = now,
                IsSummarized = false
            };

            foreach (var f in fileMetas)
            {
                userMessage.Attachments.Add(new ChatMessageAttachment
                {
                    Id = Guid.NewGuid(),
                    ChatMessageId = userMessage.Id,
                    FileId = f.Id
                });
            }

            var assistantMessage = new ChatMessage
            {
                Id = Guid.NewGuid(),
                SessionId = sessionId,
                Role = "assistant",
                Content = assistantText,
                CreatedAt = now,
                IsSummarized = false
            };

            _db.ChatMessages.AddRange(userMessage, assistantMessage);

            await _db.ChatSessions
                .Where(x => x.Id == sessionId)
                .ExecuteUpdateAsync(
                    s => s.SetProperty(x => x.LastActivityAt, now),
                    cancellationToken);

            await _db.SaveChangesAsync(cancellationToken);

            await _summaryService.UpdateSessionSummaryIfNeededAsync(
                sessionId,
                organizationId,
                userId,
                CancellationToken.None);
        }

        private async Task<(List<string> DatasetPaths, List<FileMetadata> FileMetas)> ResolveReviewerDatasetPathsAsync(
            SendMessageReviewerRequest req,
            Guid sessionId,
            int organizationId,
            CancellationToken cancellationToken)
        {
            var fileMetas = new List<FileMetadata>();
            var datasetPaths = new List<string>();

            if (req.AttachmentFileIds is { Count: > 0 })
            {
                _logger.LogInformation(
                    "Resolving {Count} reviewer attachment(s) for session {SessionId}",
                    req.AttachmentFileIds.Count, sessionId);

                fileMetas = await _db.FileMetadata
                    .AsNoTracking()
                    .Where(f =>
                        req.AttachmentFileIds.Contains(f.Id) &&
                        f.OrganizationId == organizationId &&
                        !f.IsDeleted)
                    .ToListAsync(cancellationToken);

                if (fileMetas.Count != req.AttachmentFileIds.Count)
                {
                    _logger.LogWarning(
                        "Reviewer attachment mismatch for session {SessionId} - requested {Requested}, found {Found}",
                        sessionId, req.AttachmentFileIds.Count, fileMetas.Count);
                    throw new InvalidOperationException("One or more attachment files are invalid or not accessible.");
                }

                datasetPaths = fileMetas
                    .Select(f => f.BlobUrl)
                    .Where(u => !string.IsNullOrWhiteSpace(u))
                    .Select(u => u!.Trim().Trim('"'))
                    .ToList();

                if (datasetPaths.Count != fileMetas.Count)
                {
                    _logger.LogWarning(
                        "One or more reviewer attachments are missing BlobUrl for session {SessionId}: requested {Requested}, resolved {Resolved}",
                        sessionId, fileMetas.Count, datasetPaths.Count);
                    throw new InvalidOperationException("One or more uploaded files are missing BlobUrl.");
                }

                await _db.ChatSessions
                    .Where(x => x.Id == sessionId)
                    .ExecuteUpdateAsync(
                        s => s.SetProperty(x => x.DatasetPaths, datasetPaths),
                        cancellationToken);

                return (datasetPaths, fileMetas);
            }

            var savedPaths = await _db.ChatSessions
                .AsNoTracking()
                .Where(x => x.Id == sessionId)
                .Select(x => x.DatasetPaths)
                .FirstOrDefaultAsync(cancellationToken);

            if (savedPaths is { Count: > 0 })
            {
                datasetPaths = savedPaths;
            }

            return (datasetPaths, fileMetas);
        }

        private async Task<ReviewerPreviousReviewsDto> BuildReviewerPreviousReviewsAsync(
            Guid sessionId,
            CancellationToken cancellationToken)
        {
            const int maxHistoryMessages = 20;

            var assistantMessages = await _db.ChatMessages
                .AsNoTracking()
                .Where(m => m.SessionId == sessionId && !m.IsDeleted && m.Role == "assistant")
                .OrderByDescending(m => m.CreatedAt)
                .Take(maxHistoryMessages)
                .OrderBy(m => m.CreatedAt)
                .Select(m => m.Content)
                .ToListAsync(cancellationToken);

            var events = assistantMessages
                .SelectMany(ParseSseFramesToEvents)
                .ToList();

            _logger.LogInformation(
                "Built Reviewer previous_reviews for session {SessionId} with {EventCount} event(s)",
                sessionId, events.Count);

            return new ReviewerPreviousReviewsDto
            {
                Events = events
            };
        }


        public async Task<PagedResult<ChatSessionSummaryDto>> GetSessionsForUserPagedAsync(
            int organizationId,
            string userId,
            int pageNumber,
            int pageSize,
            string? search,
            Guid? knowledgeBaseId,
            string? modelProvider,
            CancellationToken cancellationToken = default)
        {
            if (pageNumber <= 0) pageNumber = 1;
            if (pageSize <= 0) pageSize = 20;

            var query = _db.ChatSessions
                .Where(s =>
                    s.OrganizationId == organizationId &&
                    s.UserId == userId &&
                    !s.IsDeleted && s.IsSaved);

            if (!string.IsNullOrWhiteSpace(search))
            {
                query = query.Where(s =>
                    (s.Title != null && s.Title.Contains(search)) ||
                    s.UserId.Contains(search));
            }

            if (knowledgeBaseId.HasValue)
            {
                query = query.Where(s => s.KnowledgeBaseId == knowledgeBaseId.Value);
            }

            if (!string.IsNullOrWhiteSpace(modelProvider))
            {
                var provider = modelProvider.Trim();
                query = query.Where(s => s.LlmProvider == provider);
            }

            var total = await query.CountAsync(cancellationToken);

            var items = await query
                .OrderByDescending(s => s.LastActivityAt)
                .Skip((pageNumber - 1) * pageSize)
                .Take(pageSize)
                .Select(s => new ChatSessionSummaryDto
                {
                    Id = s.Id,
                    OrganizationId = s.OrganizationId,
                    KnowledgeBaseId = s.KnowledgeBaseId,
                    ProjectId = s.ProjectId,
                    Title = s.Title,
                    CreatedAt = s.CreatedAt,
                    LastActivityAt = s.LastActivityAt,
                    Mode = s.Mode,
                    LlmProvider = s.LlmProvider,
                    LlmModelKey = s.LlmModelKey,
                    LlmDisplayName = s.LlmDisplayName,

                    // Count messages per session
                    MessageCount = _db.ChatMessages
                        .Count(m => m.SessionId == s.Id && !m.IsDeleted && string.Equals(m.Role, "assistant")),

                    // First message preview
                    FirstMessagePreview = _db.ChatMessages
                        .Where(m => m.SessionId == s.Id && !m.IsDeleted && m.UserId == userId)
                        .OrderBy(m => m.CreatedAt)
                        .Select(m => ChatContentHelper.StripMetadataPrefix(m.Content))
                        .FirstOrDefault()
                })
                .ToListAsync(cancellationToken);

            foreach (var item in items)
            {
                if (!string.IsNullOrWhiteSpace(item.FirstMessagePreview))
                {
                    var words = item.FirstMessagePreview.Split(' ');
                    item.FirstMessagePreview = string.Join(" ", words.Take(10)) + (words.Length > 10 ? "..." : "");
                }
            }

            _logger.LogDebug(
                "Returning {Count}/{Total} sessions for user {UserId} in org {OrgId} (page {Page})",
                items.Count, total, userId, organizationId, pageNumber);

            return new PagedResult<ChatSessionSummaryDto>
            {
                Items = items,
                PageNumber = pageNumber,
                PageSize = pageSize,
                TotalCount = total
            };
        }
        public async Task<ChatConversationDto> GetFullConversationAsync(
        Guid sessionId,
        int organizationId,
        string userId,
        CancellationToken cancellationToken = default)
        {
            _logger.LogInformation(
                "Fetching full conversation for session {SessionId}, user {UserId}",
                sessionId, userId);

            var session = await _db.ChatSessions
            .FirstOrDefaultAsync(s =>
                s.Id == sessionId &&
                s.OrganizationId == organizationId &&
                s.UserId == userId &&
                s.IsSaved &&
                !s.IsDeleted,
                cancellationToken);


            if (session is null)
                throw new InvalidOperationException("Session not found or does not belong to this organization.");

            var messages = await _db.ChatMessages
                .Where(m =>
                    m.SessionId == sessionId &&
                    !m.IsDeleted)
                .Include(m => m.Attachments)
                    .ThenInclude(a => a.File)
                .OrderBy(m => m.CreatedAt)
                .ThenBy(m =>
                    m.Role == "user" ? 0 :
                    m.Role == "assistant" ? 1 : 2)
                .ToListAsync(cancellationToken);

            _logger.LogInformation(
                "Returning full conversation for session {SessionId} with {MessageCount} messages",
                sessionId, messages.Count);

            return new ChatConversationDto
            {
                SessionId = session.Id,
                Title = session.Title,
                CreatedAt = session.CreatedAt,
                Messages = messages.Select(ToMessageDto).ToList()
            };
        }

        public async Task SaveConversationAsync(
            Guid sessionId,
            int organizationId,
            string userId,
            CancellationToken cancellationToken = default)
        {
            var updated = await _db.ChatSessions
                .Where(s =>
                    s.Id == sessionId &&
                    s.OrganizationId == organizationId &&
                    s.UserId == userId &&
                    !s.IsDeleted)
                .ExecuteUpdateAsync(
                    s => s
                        .SetProperty(x => x.IsSaved, true)
                        .SetProperty(x => x.LastActivityAt, DateTime.UtcNow),
                    cancellationToken);

            if (updated == 0)
                throw new InvalidOperationException("Session not found or not accessible.");

            _logger.LogInformation(
                "Session {SessionId} saved by user {UserId}",
                sessionId, userId);
        }
        public async Task<IReadOnlyList<PromptSuggestionDto>> AnalyzePromptAsync(
            int organizationId,
            string userId,
            AnalyzePromptRequest request,
            CancellationToken cancellationToken = default)
        {
            if (request is null)
                throw new ArgumentNullException(nameof(request));

            var prompt = request.Prompt?.Trim() ?? "";
            if (string.IsNullOrWhiteSpace(prompt))
                return Array.Empty<PromptSuggestionDto>();

            _logger.LogInformation(
                "Analyzing prompt for user {UserId} in org {OrgId}, promptLength: {Length}",
                userId, organizationId, prompt.Length);

            var pyReq = new PythonPromptAnalyzeRequest
            {
                Prompt = prompt,
                Enabled = request.Enabled
            };

            var pyRes = await _python.AnalyzePromptAsync(pyReq, cancellationToken);

            _logger.LogInformation(
                "Prompt analysis completed for user {UserId} — {SuggestionCount} suggestions returned",
                userId, pyRes.Suggestions.Count);

            return pyRes.Suggestions
                .Select(s => new PromptSuggestionDto
                {
                    Type = s.Type,
                    Message = s.Message,
                    Severity = s.Severity
                })
                .ToList();
        }
        public async Task<(byte[] Content, string FileName, string ContentType)> DownloadSessionAsDocxAsync(
             Guid sessionId,
             int organizationId,
             string userId,
             CancellationToken cancellationToken = default)
        {
            _logger.LogInformation(
                "Downloading session {SessionId} as DOCX for user {UserId}",
                sessionId, userId);

            var session = await _db.ChatSessions
                .AsNoTracking()
                .FirstOrDefaultAsync(s =>
                    s.Id == sessionId &&
                    s.OrganizationId == organizationId &&
                    s.UserId == userId &&
                    !s.IsDeleted,
                    cancellationToken);

            if (session is null)
                throw new InvalidOperationException("Session not found or not accessible.");

            var messages = await _db.ChatMessages
                .AsNoTracking()
                .Where(m => m.SessionId == sessionId && !m.IsDeleted)
                .OrderBy(m => m.CreatedAt)
                .Select(m => new
                {
                    Role = m.Role ?? "unknown",
                    m.CreatedAt,
                    Content = m.Content ?? ""
                })
                .ToListAsync(cancellationToken);

            var title = string.IsNullOrWhiteSpace(session.Title) ? "Chat Session" : session.Title.Trim();

            var docxBytes = ChatSessionDocxExporter.Export(
                title: title,
                sessionId: session.Id,
                createdAt: session.CreatedAt,
                messages: messages.Select(x =>
                    new ChatSessionDocxExporter.ChatMessageExportItem(x.Role, x.CreatedAt, x.Content))
            );

            var safeTitle = MakeSafeFileName(title);
            var fileName = $"{safeTitle}-{session.Id}.docx";
            var contentType = "application/vnd.openxmlformats-officedocument.wordprocessingml.document";

            _logger.LogInformation(
                "DOCX export completed for session {SessionId} — {MessageCount} messages, {SizeBytes} bytes",
                sessionId, messages.Count, docxBytes.Length);

            return (docxBytes, fileName, contentType);
        }

        public async Task<PagedResult<ChatConversationSummaryDto>> SearchConversationsAsync(
            string query,
            int organizationId,
            string userId,
            int page,
            int pageSize,
            CancellationToken cancellationToken = default)
        {
            _logger.LogInformation(
                "Searching conversations for user {UserId} with query '{Query}', page {Page}",
                userId, query, page);

            var normalizedQuery = query.Trim().ToLower();

            var baseQuery = _db.ChatSessions
                .Where(s =>
                    s.OrganizationId == organizationId &&
                    s.UserId == userId &&
                    s.IsSaved &&
                    !s.IsDeleted &&
                    _db.ChatMessages.Any(m =>
                         m.SessionId == s.Id &&
                         !m.IsDeleted &&
                         m.Content.ToLower().Contains(normalizedQuery)));

            var totalCount = await baseQuery.CountAsync(cancellationToken);

            var sessions = await baseQuery
                .OrderByDescending(s => s.CreatedAt)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync(cancellationToken);

            var sessionIds = sessions.Select(s => s.Id).ToList();

            // Fetch matching messages per session for preview
            var matchingMessages = await _db.ChatMessages
                .Where(m =>
                    sessionIds.Contains(m.SessionId) &&
                    !m.IsDeleted &&
                    m.Content.ToLower().Contains(normalizedQuery))
                .GroupBy(m => m.SessionId)
                .Select(g => g.OrderBy(m => m.CreatedAt).First())
                .ToListAsync(cancellationToken);

            var messagesBySession = matchingMessages.ToDictionary(m => m.SessionId);

            _logger.LogInformation(
                "Search returned {TotalCount} conversations for query '{Query}'",
                totalCount, query);

            var items = sessions.Select(s => new ChatConversationSummaryDto
            {
                SessionId = s.Id,
                Title = s.Title,
                CreatedAt = s.CreatedAt,
                MatchingMessagePreview = messagesBySession.TryGetValue(s.Id, out var msg)
                    ? msg.Content
                    : null
            }).ToList();

            return new PagedResult<ChatConversationSummaryDto>
            {
                Items = items,
                TotalCount = totalCount,
                PageNumber = page,
                PageSize = pageSize
            };
        }

        public async Task<string> RefineQueryAsync(RefineQueryRequest request, CancellationToken cancellationToken = default)
        {
            var pythonRequest = new PythonRefineQueryRequest
            {
                DraftQuery = request.DraftQuery
            };

            var pythonResponse = await _python.RefineQueryAsync(pythonRequest, cancellationToken);

            return pythonResponse?.Suggestion ?? string.Empty;
        }

        #region Mapping helpers

        private static string MakeSafeFileName(string input)
        {
            var invalidChars = Path.GetInvalidFileNameChars();
            var sanitized = new string(input.Select(c => invalidChars.Contains(c) ? '_' : c).ToArray());
            sanitized = sanitized.Trim();
            
            var reservedNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
                    {
                "CON", "PRN", "AUX", "NUL", "COM1", "COM2", "COM3", "COM4", 
                "LPT1", "LPT2", "LPT3", "LPT4" };
                if (string.IsNullOrEmpty(sanitized) || reservedNames.Contains(sanitized))
               sanitized = "export";
            
                return sanitized.Length > 60 ? sanitized[..60] : sanitized;
        }
        private static ChatSessionDto ToSessionDto(ChatSession session)
        => new()
        {
            Id = session.Id,
            OrganizationId = session.OrganizationId,
            KnowledgeBaseId = session.KnowledgeBaseId,
            ProjectId = session.ProjectId,
            UserId = session.UserId,
            Mode = session.Mode,
            ModelProvider = session.LlmProvider,
            LlmProvider = session.LlmProvider,
            LlmModelKey = session.LlmModelKey,
            LlmDisplayName = session.LlmDisplayName,
            Title = session.Title,
            CreatedAt = session.CreatedAt,
            LastActivityAt = session.LastActivityAt
        };

        private ChatMessageDto ToMessageDto(ChatMessage message)
        {
            var role = Enum.TryParse<ChatMessageRole>(
                message.Role,
                ignoreCase: true,
                out var parsed)
                ? parsed
                : ChatMessageRole.User;

            return new ChatMessageDto
            {
                Id = message.Id,
                SessionId = message.SessionId,
                Role = message.Role,
                Content = message.Content,
                UserId = message.UserId,
                CreatedAt = message.CreatedAt,
                Rating = message.Rating,
                FeedbackComment = message.FeedbackComment,

                Attachments = message.Attachments
                    .Select(a => new ChatAttachmentDto
                    {
                        Id = a.Id,
                        FileId = a.FileId,
                        FileName = a.File.FileName,
                        ContentType = a.File.ContentType,
                        SizeBytes = a.File.FileSizeBytes
                    })
                    .ToList()
            };
        }

        private static ChatSessionSummaryDto ToSessionSummaryDto(ChatSession session)
            => new()
            {
                Id = session.Id,
                OrganizationId = session.OrganizationId,
                KnowledgeBaseId = session.KnowledgeBaseId,
                ProjectId = session.ProjectId,
                Title = session.Title,
                Mode = session.Mode,
                LlmProvider = session.LlmProvider,
                LlmModelKey = session.LlmModelKey,
                LlmDisplayName = session.LlmDisplayName,
                CreatedAt = session.CreatedAt,
                LastActivityAt = session.LastActivityAt
            };

        private async Task<bool> GetAutoSaveEnabledAsync(
            int organizationId,
            string userId,
            CancellationToken cancellationToken)
                {
                    return await _db.UserPreferences
                        .AsNoTracking()
                        .Where(p => p.OrganizationId == organizationId && p.UserId == userId && !p.IsDeleted)
                        .Select(p => p.AutoSaveConversationsEnabled)
                        .FirstOrDefaultAsync(cancellationToken);
        }

        private static List<object> ParseSseFramesToEvents(string rawContent)
        {
            var events = new List<object>();

            var frames = rawContent.Split("\n\n", StringSplitOptions.RemoveEmptyEntries);

            foreach (var frame in frames)
            {
                var dataLine = frame
                    .Split('\n', StringSplitOptions.RemoveEmptyEntries)
                    .FirstOrDefault(l => l.StartsWith("data:", StringComparison.OrdinalIgnoreCase));

                if (dataLine is null) continue;

                var json = dataLine["data:".Length..].Trim();

                if (string.IsNullOrWhiteSpace(json)) continue;

                try
                {
                    var obj = JsonSerializer.Deserialize<JsonElement>(json);
                    events.Add(obj);
                }
                catch
                {
                    // skip malformed frames
                }
            }

            return events;
        }
        #endregion
    }
}
