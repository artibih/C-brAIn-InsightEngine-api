using Cbrain.Application.Config;
using Cbrain.Application.Services;
using Cbrain.DTOs.Graph;
using Cbrain.Infrastructure.External.Python;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Moq;
using Moq.Protected;
using System.Net;
using System.Text;

namespace Cbrain.Application.Services.Tests
{
    [TestClass]
    public class KnowledgeGraphServiceTests
    {
        private static KnowledgeGraphClient BuildClient(Func<HttpRequestMessage, HttpResponseMessage> handler)
        {
            var handlerMock = new Mock<HttpMessageHandler>();
            handlerMock
                .Protected()
                .Setup<Task<HttpResponseMessage>>("SendAsync",
                    ItExpr.IsAny<HttpRequestMessage>(),
                    ItExpr.IsAny<CancellationToken>())
                .ReturnsAsync((HttpRequestMessage req, CancellationToken _) => handler(req));

            var http = new HttpClient(handlerMock.Object)
            {
                BaseAddress = new Uri("https://kg.test/")
            };

            var options = Options.Create(new KnowledgeGraphApiSettings
            {
                BaseUrl = "https://kg.test/"
            });

            return new KnowledgeGraphClient(http, options, new Mock<ILogger<KnowledgeGraphClient>>().Object);
        }

        private static KnowledgeGraphService BuildService(KnowledgeGraphClient client) =>
            new(client, new Mock<ILogger<KnowledgeGraphService>>().Object);

        [TestMethod]
        public async Task SearchAsync_DeserializesSnakeCasePayload()
        {
            const string json = """
                {
                  "query": "amyloid",
                  "results": [
                    { "id": "n1", "label": "Paper", "name": "Amyloid", "degree": 4 }
                  ]
                }
                """;

            var client = BuildClient(req =>
            {
                StringAssert.Contains(req.RequestUri!.PathAndQuery, "/api/v1/graph/search");
                StringAssert.Contains(req.RequestUri!.Query, "q=amyloid");
                return new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = new StringContent(json, Encoding.UTF8, "application/json")
                };
            });

            var service = BuildService(client);
            var result = await service.SearchAsync("amyloid", null, 10, 0);

            Assert.AreEqual("amyloid", result.Query);
            Assert.AreEqual(1, result.Results.Count);
            Assert.AreEqual("n1", result.Results[0].Id);
            Assert.AreEqual(4, result.Results[0].Degree);
        }

        [TestMethod]
        public async Task GetNodeAsync_Returns404AsNull()
        {
            var client = BuildClient(_ => new HttpResponseMessage(HttpStatusCode.NotFound)
            {
                Content = new StringContent("{\"detail\":\"not found\"}")
            });

            var service = BuildService(client);
            var node = await service.GetNodeAsync("missing");

            Assert.IsNull(node);
        }

        [TestMethod]
        public async Task GetNeighborsAsync_ParsesTruncatedBlock()
        {
            const string json = """
                {
                  "nodes": [{ "id": "n1", "label": "Paper", "properties": {}, "degree": 3 }],
                  "edges": [],
                  "truncated": { "nodes": true, "hidden_neighbors": 42 }
                }
                """;

            var client = BuildClient(req =>
            {
                StringAssert.Contains(req.RequestUri!.PathAndQuery, "/api/v1/graph/neighbors");
                StringAssert.Contains(req.RequestUri!.Query, "rel_types=SUPPORTS%2CCONTRADICTS");
                return new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = new StringContent(json, Encoding.UTF8, "application/json")
                };
            });

            var service = BuildService(client);
            var result = await service.GetNeighborsAsync("n1", depth: 1, limit: 50, relTypes: "SUPPORTS,CONTRADICTS");

            Assert.AreEqual(1, result.Nodes.Count);
            Assert.IsNotNull(result.Truncated);
            Assert.AreEqual(42, result.Truncated!.HiddenNeighbors);
            Assert.IsTrue(result.Truncated.Nodes);
        }

        [TestMethod]
        public async Task GetNodesBatchAsync_SerializesSnakeCaseRequest()
        {
            string? sentBody = null;

            var client = BuildClient(req =>
            {
                Assert.AreEqual(HttpMethod.Post, req.Method);
                StringAssert.Contains(req.RequestUri!.PathAndQuery, "/api/v1/graph/nodes/batch");
                sentBody = req.Content!.ReadAsStringAsync().GetAwaiter().GetResult();
                return new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = new StringContent("{\"nodes\":[]}", Encoding.UTF8, "application/json")
                };
            });

            var service = BuildService(client);
            await service.GetNodesBatchAsync(new NodeBatchRequestDto { Ids = new List<string> { "a", "b" } });

            Assert.IsNotNull(sentBody);
            StringAssert.Contains(sentBody!, "\"ids\":[\"a\",\"b\"]");
        }

        [TestMethod]
        public async Task ExportAsync_SerializesSnakeCaseNodeIds()
        {
            string? sentBody = null;

            var client = BuildClient(req =>
            {
                sentBody = req.Content!.ReadAsStringAsync().GetAwaiter().GetResult();
                return new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = new StringContent("{\"nodes\":[],\"edges\":[]}", Encoding.UTF8, "application/json")
                };
            });

            var service = BuildService(client);
            await service.ExportAsync(new ExportRequestDto { NodeIds = new List<string> { "x", "y" } });

            Assert.IsNotNull(sentBody);
            StringAssert.Contains(sentBody!, "\"node_ids\":[\"x\",\"y\"]");
        }

        [TestMethod]
        public async Task StreamPathsAsync_ForwardsEachSseFrame()
        {
            const string sse =
                "event: path\ndata: {\"length\":1}\n\n" +
                "event: path\ndata: {\"length\":2}\n\n" +
                "event: done\ndata: {\"total\":2}\n\n";

            var client = BuildClient(req =>
            {
                StringAssert.Contains(req.RequestUri!.PathAndQuery, "/api/v1/graph/paths/stream");
                StringAssert.Contains(req.RequestUri!.Query, "from_id=a");
                StringAssert.Contains(req.RequestUri!.Query, "to_id=b");

                var content = new StringContent(sse, Encoding.UTF8);
                content.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("text/event-stream");
                return new HttpResponseMessage(HttpStatusCode.OK) { Content = content };
            });

            var service = BuildService(client);
            var frames = new List<string>();

            await service.StreamPathsAsync("a", "b", 3, 5, frame =>
            {
                frames.Add(frame);
                return Task.CompletedTask;
            });

            Assert.AreEqual(3, frames.Count);
            StringAssert.Contains(frames[0], "event: path");
            StringAssert.Contains(frames[0], "\"length\":1");
            StringAssert.Contains(frames[2], "event: done");
        }

        [TestMethod]
        public async Task GetStatsAsync_DeserializesSnakeCaseCounts()
        {
            const string json = """
                {
                  "node_total": 100,
                  "relationship_total": 250,
                  "nodes_by_label": { "Paper": 10, "Claim": 20 },
                  "relationships_by_type": { "SUPPORTS": 40 }
                }
                """;

            var client = BuildClient(_ => new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(json, Encoding.UTF8, "application/json")
            });

            var service = BuildService(client);
            var stats = await service.GetStatsAsync();

            Assert.AreEqual(100, stats.NodeTotal);
            Assert.AreEqual(250, stats.RelationshipTotal);
            Assert.AreEqual(10, stats.NodesByLabel["Paper"]);
            Assert.AreEqual(40, stats.RelationshipsByType["SUPPORTS"]);
        }
    }
}
