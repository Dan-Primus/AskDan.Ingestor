using AskDan.Ingestor.Models;

namespace AskDan.Ingestor.Services
{
    public class FingerprintService
    {
        public List<Chunk> FilterChangedChunks(List<Chunk> chunks)
        {
            // TODO: Hash each chunk and compare with tracker store
            return chunks;
        }
    }
}
