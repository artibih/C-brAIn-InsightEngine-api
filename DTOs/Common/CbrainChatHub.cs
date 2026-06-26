using Microsoft.AspNetCore.SignalR;

namespace Cbrain.DTOs.Common
{
    public class CbrainChatHub : Hub
    {
        public async Task JoinSessionGroup(Guid sessionId)
        {
            await Groups.AddToGroupAsync(Context.ConnectionId, sessionId.ToString());
        }

        public Task SendChunkAsync(Guid sessionId, string delta, bool isFinal)
        {
            var payload = new ChatStreamChunkDto
            {
                SessionId = sessionId,
                Delta = delta,
                IsFinalChunk = isFinal
            };

            return Clients.Group(sessionId.ToString())
                .SendAsync("ReceiveChunk", payload);
        }

        public Task SendCompletedAsync(Guid sessionId, string? message = null)
        {
            var payload = new ChatStreamCompletedDto
            {
                SessionId = sessionId,
                Success = true,
                Message = message ?? "Completed"
            };

            return Clients.Group(sessionId.ToString())
                .SendAsync("StreamCompleted", payload);
        }

        public Task SendErrorAsync(Guid sessionId, string errorCode, string message)
        {
            var payload = new ChatStreamErrorDto
            {
                SessionId = sessionId,
                ErrorCode = errorCode,
                Message = message
            };

            return Clients.Group(sessionId.ToString())
                .SendAsync("StreamError", payload);
        }
    }
}
