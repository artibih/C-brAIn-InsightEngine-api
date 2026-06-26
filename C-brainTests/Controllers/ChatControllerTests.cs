using Microsoft.Extensions.Logging;
using Moq;
using Cbrain.Application.Interfaces;

namespace Cbrain.Controllers.Tests
{
    [TestClass]
    public class ChatControllerTests
    {
        private ChatController _controller = null!;
        private Mock<IChatService> _chatServiceMock = null!;
        private Mock<ILlmSelectionResolver> _llmSelectionResolverMock = null!;
        private Mock<ILogger<ChatController>> _loggerMock = null!;

        [TestInitialize]
        public void Setup()
        {
            _chatServiceMock = new Mock<IChatService>();
            _llmSelectionResolverMock = new Mock<ILlmSelectionResolver>();
            _loggerMock = new Mock<ILogger<ChatController>>();
            _controller = new ChatController(
                _chatServiceMock.Object,
                _llmSelectionResolverMock.Object,
                _loggerMock.Object);
        }
    }
}
