namespace AskDan.Ingestor.Models
{
    public class Chunk
    {
        public string Id { get; set; }
        public string Text { get; set; }
        public Dictionary<string, string> Metadata { get; set; } = new();
        public string Fingerprint { get; set; }
    }
}
