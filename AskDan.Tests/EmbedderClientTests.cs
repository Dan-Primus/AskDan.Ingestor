using System.Threading.Tasks;
using Xunit;
//using AskDan.Ingestor.Services.Embedder;
using System.Net.Http;
using System;
using AskDan.Ingestor.Services;

namespace AskDan.Tests
{
    public class EmbedderClientTests
    {
        [Fact]
        public async Task EmbedText_ReturnsVector()
        {
            var client = new HttpClient { BaseAddress = new Uri("http://localhost:8001") };
            var embedder = new EmbedderClient(client);

            var result = await embedder.EmbedTextAsync("public class CustomerController { }");

            Assert.NotNull(result);
            Assert.True(result.Length > 0);
        }
    }
}
