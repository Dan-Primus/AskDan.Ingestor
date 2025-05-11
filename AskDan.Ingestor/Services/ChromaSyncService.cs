using AskDan.Ingestor.Models;

namespace AskDan.Ingestor.Services
{
    public class ChromaSyncService
    {
        public Task SyncChunksAsync(List<Chunk> chunks, SolutionConfig config)
        {
            // TODO: Call embed server + push to Chroma
            return Task.CompletedTask;
        }
    }
}
