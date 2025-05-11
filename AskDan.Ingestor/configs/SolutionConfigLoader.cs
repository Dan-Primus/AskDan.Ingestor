// Config/SolutionConfigLoader.cs
using AskDan.Ingestor.Models;
using System.Text.Json;

namespace AskDan.Ingestor.Config
{
    public class SolutionConfigLoader
    {
        public static IEnumerable<SolutionConfig> LoadAll(string configDirectory)
        {
            var configs = new List<SolutionConfig>();

            foreach (var file in Directory.GetFiles(configDirectory, "*.json"))
            {
                var json = File.ReadAllText(file);
                var config = JsonSerializer.Deserialize<SolutionConfig>(json);
                if (config != null)
                {
                    configs.Add(config);
                }
            }

            return configs;
        }
    }
}
