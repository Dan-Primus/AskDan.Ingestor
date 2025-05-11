namespace AskDan.Ingestor.Models
{
    public class DocChunkResult
    {
        public string Type { get; set; }          // "pdf" or "docx"
        public int ChunkIndex { get; set; }
        public string Text { get; set; }
        public int TokenCount { get; set; }
        public int SplitCount { get; set; }
    }

}
