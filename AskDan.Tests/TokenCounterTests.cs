using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Xunit;
//using Moq;
//using Moq.Protected;
using System.Collections.Generic;

namespace AskDan.Tests
{
    public class TokenCounterTests
    {
        [Fact]
        public async Task GetTokenCountAsync_ReturnsRealTokenCount_FromLiveServer()
        {
            var httpClient = new HttpClient
            {
                BaseAddress = new Uri("http://localhost:8001") // Your API address
            };

            var counter = new TokenCounter(httpClient);
            var result = await counter.GetTokenCountAsync("The quick brown fox");

            Assert.True(result > 0);
        }
    }
}
