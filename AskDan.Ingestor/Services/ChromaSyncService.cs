using System.Net.Http;
using System.Text;
using System.Text.Json;
using AskDan.Ingestor.Models;

namespace AskDan.Ingestor.Services
{
    public class ChromaSyncService
    {
        private readonly HttpClient _httpClient;

        public ChromaSyncService(HttpClient httpClient)
        {
            _httpClient = httpClient;
        }

        public async Task SyncChunksAsync(List<Chunk> chunks)
        {
            foreach (var chunk in chunks)
            {
                await SyncChunkAsync(chunk, embedding: null);
            }
        }

        public async Task SyncChunkAsync(Chunk chunk, float[]? embedding)
        {
            var payload = new
            {
                text = chunk.Text,
                id = chunk.Id,
                metadata = chunk.Metadata,
                embedding = embedding // optional; null if not provided
            };

            var content = new StringContent(
                JsonSerializer.Serialize(payload),
                Encoding.UTF8,
                "application/json"
            );

            var response = await _httpClient.PostAsync("/embed", content);
            response.EnsureSuccessStatusCode(); // throws if not 2xx
        }
    }
}
