// AskDan.Tests/TestHelpers/TestFactory.cs
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using AskDan.Ingestor.Services;
using AskDan.Ingestor.configs;

namespace AskDan.Tests.TestHelpers
{
    public static class TestFactory
    {
        public static ILogger<T> CreateLogger<T>()
        {
            var loggerFactory = LoggerFactory.Create(builder => builder.AddConsole());
            return loggerFactory.CreateLogger<T>();
        }

        public static IOptions<IngestionOptions> CreateOptions(bool verbose = false)
        {
            return Options.Create(new IngestionOptions
            {
                VerboseLogging = verbose
            });
        }
    }
}
