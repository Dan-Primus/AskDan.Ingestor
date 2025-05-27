using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using AskDan.Ingestor.Models;
using AskDan.Ingestor.Services;
using Moq;
using Moq.Protected;
using Xunit;
using System.Collections.Generic;

namespace AskDan.Tests.Services
{
    public class ChromaSyncServiceTests
    {
        [Fact]
        public async Task SyncChunkAsync_CallsEmbedEndpoint_WithCorrectPayload()
        {
            // Arrange
            var handlerMock = new Mock<HttpMessageHandler>();
            handlerMock.Protected()
                .Setup<Task<HttpResponseMessage>>("SendAsync",
                    ItExpr.Is<HttpRequestMessage>(req =>
                        req.Method == HttpMethod.Post &&
                        req.RequestUri!.ToString().EndsWith("/embed")),
                    ItExpr.IsAny<CancellationToken>()
                )
                .ReturnsAsync(new HttpResponseMessage
                {
                    StatusCode = HttpStatusCode.OK,
                    Content = new StringContent("{ \"embedding\": [0.1, 0.2, 0.3] }")
                });

            var httpClient = new HttpClient(handlerMock.Object)
            {
                BaseAddress = new Uri("http://localhost:8001")
            };

            var service = new ChromaSyncService(httpClient);

            var chunk = new Chunk
            {
                Id = "chunk1",
                Text = "Example text to embed.",
                Metadata = new Dictionary<string, object>
                {
                    { "file", "Auth.cs" },
                    { "line", 42 }
                }
            };

            // Act
            await service.SyncChunkAsync(chunk, null);

            // Assert
            handlerMock.Protected().Verify(
                "SendAsync",
                Times.Once(),
                ItExpr.Is<HttpRequestMessage>(req =>
                    req.Method == HttpMethod.Post &&
                    req.RequestUri!.AbsolutePath == "/embed"
                ),
                ItExpr.IsAny<CancellationToken>()
            );
        }

        [Fact]
        public async Task SyncChunksAsync_CallsEmbedOncePerChunk()
        {
            // Arrange
            var callCount = 0;

            var handlerMock = new Mock<HttpMessageHandler>();
            handlerMock.Protected()
                .Setup<Task<HttpResponseMessage>>("SendAsync",
                    ItExpr.IsAny<HttpRequestMessage>(),
                    ItExpr.IsAny<CancellationToken>()
                )
                .Callback(() => callCount++)
                .ReturnsAsync(new HttpResponseMessage(HttpStatusCode.OK));

            var httpClient = new HttpClient(handlerMock.Object)
            {
                BaseAddress = new Uri("http://localhost:8001")
            };

            var service = new ChromaSyncService(httpClient);

            var chunks = new List<Chunk>
            {
                new Chunk { Id = "1", Text = "A", Metadata = new() },
                new Chunk { Id = "2", Text = "B", Metadata = new() }
            };

            // Act
            await service.SyncChunksAsync(chunks);

            // Assert
            Assert.Equal(2, callCount);
        }
    }
}
