using Microsoft.AspNetCore.Mvc.RazorPages;
using AskDan.Ingestor.Config;
using AskDan.Ingestor.configs;
using AskDan.Ingestor.Models;

public class IndexModel : PageModel
{
    private readonly ConfigDirectoryProvider _provider;

    public List<SolutionConfig> Configs { get; set; } = new();

    public IndexModel(ConfigDirectoryProvider provider)
    {
        _provider = provider;
    }

    public void OnGet()
    {
        Configs = SolutionConfigLoader.LoadAll(_provider.DirectoryPath).ToList();
    }
}