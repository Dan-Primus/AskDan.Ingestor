using System.Net.Http;
using System.Net.Http.Json;

namespace AskDan.Ingestor.Services
{
    public class EmbedderClient
    {
        private readonly HttpClient _httpClient;

        public EmbedderClient(HttpClient httpClient)
        {
            _httpClient = httpClient;
        }

        public async Task<float[]?> EmbedTextAsync(string text)
        {
            var response = await _httpClient.PostAsJsonAsync("/embed", new { text });
            response.EnsureSuccessStatusCode();

            var result = await response.Content.ReadFromJsonAsync<EmbedResponse>();
            return result?.Embedding ?? Array.Empty<float>();
        }

        private class EmbedResponse
        {
            public float[] Embedding { get; set; }
        }
    }
}


