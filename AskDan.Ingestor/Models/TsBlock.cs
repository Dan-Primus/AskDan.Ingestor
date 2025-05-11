namespace AskDan.Ingestor.Models
{
    public class TsBlock
    {
        public string Type { get; set; }           // "class", "function", "method"
        public string Name { get; set; }
        public string Code { get; set; }
        public string ClassName { get; set; }      // optional, only for method type
    }
}
