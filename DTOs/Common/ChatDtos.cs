using System;
using System.Collections.Generic;

namespace Cbrain.DTOs.Common
{
    public enum ChatMessageRole
    {
        User = 0,
        Assistant = 1,
        System = 2
    }

    public sealed class ChatSessionDto
    {
        public Guid Id { get; init; }
        public int OrganizationId { get; init; }
        public Guid? ProjectId { get; init; }
        public Guid? KnowledgeBaseId { get; init; }
        public string UserId { get; init; } = default!;
        public string Mode { get; init; } = default!;
        public string ModelProvider { get; init; } = default!;
        public string LlmProvider { get; init; } = default!;
        public string LlmModelKey { get; init; } = default!;
        public string? LlmDisplayName { get; init; }
        public string? Title { get; init; }
        public DateTime CreatedAt { get; init; }
        public DateTime LastActivityAt { get; init; }
    }

    public sealed class ChatMessageDto
    {
        public Guid Id { get; init; }
        public Guid SessionId { get; init; }
        public string Role { get; init; }
        public string Content { get; init; } = string.Empty;
        public string? UserId { get; init; }
        public DateTime CreatedAt { get; init; }
        public int? Rating { get; init; }
        public string? FeedbackComment { get; init; }

        public IReadOnlyList<ChatAttachmentDto> Attachments { get; set; }
            = Array.Empty<ChatAttachmentDto>();

    }

    public sealed class ChatSessionWithMessagesDto
    {
        public ChatSessionDto Session { get; init; } = default!;
        public IReadOnlyList<ChatMessageDto> Messages { get; init; } = Array.Empty<ChatMessageDto>();
    }

    public sealed class ChatSessionSummaryDto
    {
        public Guid Id { get; init; }
        public int OrganizationId { get; init; }
        public Guid? ProjectId { get; init; }
        public Guid? KnowledgeBaseId { get; init; }
        public string? Title { get; init; }
        public string? Mode { get; init; }
        public string? LlmProvider { get; init; }
        public string? LlmModelKey { get; init; }
        public string? LlmDisplayName { get; init; }
        public DateTime CreatedAt { get; init; }
        public DateTime LastActivityAt { get; init; }

        public string? FirstMessagePreview { get; set; }
        public int MessageCount { get; set; }
    }
}
