using Cbrain.Application.Interfaces;
using Cbrain.Controllers;
using Cbrain.DTOs.Common;
using Cbrain.DTOs.Graph;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Moq;

namespace Cbrain.Controllers.Tests
{
    [TestClass]
    public class KnowledgeGraphControllerTests
    {
        private KnowledgeGraphController _controller = null!;
        private Mock<IKnowledgeGraphService> _serviceMock = null!;
        private Mock<ILogger<KnowledgeGraphController>> _loggerMock = null!;

        [TestInitialize]
        public void Setup()
        {
            _serviceMock = new Mock<IKnowledgeGraphService>();
            _loggerMock = new Mock<ILogger<KnowledgeGraphController>>();
            _controller = new KnowledgeGraphController(_serviceMock.Object, _loggerMock.Object);
        }

        [TestMethod]
        public async Task Search_EmptyQuery_ReturnsBadRequest()
        {
            var result = await _controller.Search(q: "", label: null, limit: 20);

            var bad = result.Result as BadRequestObjectResult;
            Assert.IsNotNull(bad);
            var body = bad!.Value as ApiResponse<SearchResponseDto>;
            Assert.IsNotNull(body);
            Assert.IsFalse(body!.Success);
        }

        [TestMethod]
        public async Task Search_ValidQuery_DelegatesAndReturnsOk()
        {
            var expected = new SearchResponseDto
            {
                Query = "amyloid",
                Results = new List<SearchHitDto>
                {
                    new() { Id = "x", Label = "Paper", Name = "Amyloid beta", Degree = 5 }
                }
            };

            _serviceMock
                .Setup(s => s.SearchAsync("amyloid", null, 10, 0, It.IsAny<CancellationToken>()))
                .ReturnsAsync(expected);

            var result = await _controller.Search("amyloid", null, 10);

            var ok = result.Result as OkObjectResult;
            Assert.IsNotNull(ok);
            var body = ok!.Value as ApiResponse<SearchResponseDto>;
            Assert.IsNotNull(body);
            Assert.IsTrue(body!.Success);
            Assert.AreSame(expected, body.Data);
        }

        [TestMethod]
        public async Task GetNode_NotFound_ReturnsNotFound()
        {
            _serviceMock
                .Setup(s => s.GetNodeAsync("missing", It.IsAny<CancellationToken>()))
                .ReturnsAsync((NodeDto?)null);

            var result = await _controller.GetNode("missing");

            var nf = result.Result as NotFoundObjectResult;
            Assert.IsNotNull(nf);
        }

        [TestMethod]
        public async Task GetNode_Found_ReturnsOk()
        {
            var node = new NodeDto { Id = "n1", Label = "Paper" };
            _serviceMock
                .Setup(s => s.GetNodeAsync("n1", It.IsAny<CancellationToken>()))
                .ReturnsAsync(node);

            var result = await _controller.GetNode("n1");

            var ok = result.Result as OkObjectResult;
            Assert.IsNotNull(ok);
            var body = ok!.Value as ApiResponse<NodeDto>;
            Assert.IsTrue(body!.Success);
            Assert.AreEqual("n1", body.Data!.Id);
        }

        [TestMethod]
        public async Task GetNeighbors_ClampsDepthAndLimit()
        {
            _serviceMock
                .Setup(s => s.GetNeighborsAsync("x", 4, 500, null, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new SubgraphResponseDto())
                .Verifiable();

            await _controller.GetNeighbors(id: "x", depth: 99, limit: 9999, relTypes: null);

            _serviceMock.Verify();
        }

        [TestMethod]
        public async Task GetPath_MissingIds_ReturnsBadRequest()
        {
            var result = await _controller.GetPath(fromId: "", toId: "", maxDepth: 4);

            Assert.IsInstanceOfType(result.Result, typeof(BadRequestObjectResult));
        }

        [TestMethod]
        public async Task Export_Empty_ReturnsBadRequest()
        {
            var result = await _controller.Export(new ExportRequestDto { NodeIds = new List<string>() });

            Assert.IsInstanceOfType(result.Result, typeof(BadRequestObjectResult));
        }

        [TestMethod]
        public async Task StreamPaths_MissingIds_WritesErrorFrame()
        {
            var httpContext = new DefaultHttpContext();
            httpContext.Response.Body = new MemoryStream();
            _controller.ControllerContext = new ControllerContext { HttpContext = httpContext };

            var actionResult = await _controller.StreamPaths(fromId: "", toId: "", maxDepth: 4, limit: 20);

            Assert.IsInstanceOfType(actionResult, typeof(EmptyResult));
            Assert.AreEqual(400, httpContext.Response.StatusCode);

            httpContext.Response.Body.Position = 0;
            using var reader = new StreamReader(httpContext.Response.Body);
            var payload = await reader.ReadToEndAsync();
            StringAssert.Contains(payload, "event: error");
        }

        [TestMethod]
        public async Task StreamPaths_Success_ForwardsFrames()
        {
            _serviceMock
                .Setup(s => s.StreamPathsAsync(
                    "a", "b", 3, 5,
                    It.IsAny<Func<string, Task>>(),
                    It.IsAny<CancellationToken>()))
                .Returns((string _, string _, int _, int _, Func<string, Task> onFrame, CancellationToken _) =>
                    onFrame("event: path\ndata: {\"length\":1}\n\n"));

            var httpContext = new DefaultHttpContext();
            httpContext.Response.Body = new MemoryStream();
            _controller.ControllerContext = new ControllerContext { HttpContext = httpContext };

            var actionResult = await _controller.StreamPaths(fromId: "a", toId: "b", maxDepth: 3, limit: 5);

            Assert.IsInstanceOfType(actionResult, typeof(EmptyResult));

            httpContext.Response.Body.Position = 0;
            using var reader = new StreamReader(httpContext.Response.Body);
            var payload = await reader.ReadToEndAsync();
            StringAssert.Contains(payload, "event: path");
            StringAssert.Contains(payload, "\"length\":1");
        }
    }
}
