using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using AskDan.Ingestor.Services;
using AskDan.Ingestor.Config;
using global::AskDan.Ingestor.configs;


namespace AskDan.Tests
{


    namespace AskDan.Tests
    {
        public abstract class ChunkerServiceTestBase
        {
            protected readonly ILogger<ChunkerService> Logger;
            protected readonly IOptions<IngestionOptions> Options;
            protected readonly ChunkerService Chunker;

            protected ChunkerServiceTestBase()
            {
                var loggerFactory = LoggerFactory.Create(builder => builder.AddConsole());
                Logger = loggerFactory.CreateLogger<ChunkerService>();

                Options = Microsoft.Extensions.Options.Options.Create(new IngestionOptions
                {
                    VerboseLogging = true // globally enable or disable logging for tests
                });

                Chunker = new ChunkerService(Logger, Options);
            }
        }
    }

}
