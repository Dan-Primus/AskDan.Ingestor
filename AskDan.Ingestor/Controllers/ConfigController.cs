// Controllers/ConfigController.cs
using Microsoft.AspNetCore.Mvc;
using AskDan.Ingestor.Config;

[ApiController]
[Route("[controller]")]
public class ConfigController : ControllerBase
{
    [HttpGet("reload")]
    public IActionResult Reload()
    {
        var configs = SolutionConfigLoader.LoadAll("configs");
        return Ok(new
        {
            Count = configs.Count(),
            Solutions = configs.Select(c => c.SolutionName)
        });
    }
}
