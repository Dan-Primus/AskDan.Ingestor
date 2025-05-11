namespace AskDan.Ingestor.configs
{
    public class ConfigDirectoryProvider
    {
        public string DirectoryPath { get; }

        public ConfigDirectoryProvider(string path)
        {
            DirectoryPath = path;
        }
    }
}
