namespace AskDan.Ingestor.Services
{
    using AskDan.Ingestor.Config;
    using AskDan.Ingestor.configs;
    using AskDan.Ingestor.Models;
    using Microsoft.Extensions.Hosting;
    using Microsoft.Extensions.Logging;
    using System.Net.Http;

    public class IngestionWorker : BackgroundService
    {
        private readonly ILogger<IngestionWorker> _logger;
        private readonly ChunkerService _chunker;
        private readonly FingerprintService _fingerprinter;
        private readonly ChromaSyncService _syncService;
        private readonly IConfiguration _config;
        private readonly EmbedderClient _embedderClient;
        private string _configDirectory;
        private string _configPath;

        public IngestionWorker(
            ILogger<IngestionWorker> logger,
            ChunkerService chunker,
            FingerprintService fingerprinter,
            ChromaSyncService syncService,
            IConfiguration config,
            ConfigDirectoryProvider provider,
            EmbedderClient embedderClient)
        {
            _logger = logger;
            _chunker = chunker;
            _fingerprinter = fingerprinter;
            _syncService = syncService;
            _config = config;
            _configDirectory = config["ConfigDirectory"] ?? "configs";
            _configPath = provider.DirectoryPath;
            _embedderClient = embedderClient;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            _logger.LogInformation("Ask Dan Ingestion Worker started.");

            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    var configs = SolutionConfigLoader.LoadAll("configs");
                    foreach (var config in configs)
                    {
                        _logger.LogInformation($"Ingesting: {config.SolutionName}");

                        var chunks = _chunker.ChunkCode(config.CodeRootPath);
                        var changedChunks = _fingerprinter.FilterChangedChunks(chunks);
                        await _syncService.SyncChunksAsync(changedChunks);
                    }

                    _logger.LogInformation("All configured solutions ingested.");
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error during ingestion.");
                }

                await Task.Delay(TimeSpan.FromHours(1), stoppingToken);
            }
        }

        public async Task IngestFolderAsync(string rootPath)
        {
            //var chunker = new ChunkerService(_logger, _options);
            var allChunks = new List<Chunk>();

            // 1. Chunk all supported file types
            allChunks.AddRange(await _chunker.ChunkCode_RoslynAsync(rootPath));
            allChunks.AddRange(await _chunker.ChunkTypeScriptFileAsync(rootPath));
            allChunks.AddRange(await _chunker.ChunkHtmlFilesAsync(rootPath));

            foreach (var file in Directory.GetFiles(rootPath, "*.*", SearchOption.AllDirectories))
            {
                if (file.EndsWith(".docx") || file.EndsWith(".pdf"))
                {
                    allChunks.AddRange(await _chunker.ChunkDocFileAsync(file));
                }
            }

            _logger.LogInformation($"Total chunks to embed: {allChunks.Count}");

            // 2. Embed and sync to ChromaDB
            //var embedder = new EmbedderClient(_httpClient); // or inject it
            //var chromaSync = new ChromaSyncService(_logger, _options); // or inject it

            foreach (var chunk in allChunks)
            {
                try
                {
                    var embedding = await _embedderClient.EmbedTextAsync(chunk.Text);
                    await _syncService.SyncChunkAsync(chunk, embedding);
                }
                catch (Exception ex)
                {
                    _logger.LogError($"Failed to embed/store chunk {chunk.Id}: {ex.Message}");
                }
            }

            _logger.LogInformation("Ingestion complete.");
        }

    }
}
