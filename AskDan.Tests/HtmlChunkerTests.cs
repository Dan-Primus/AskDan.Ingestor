using System.Text;
using Xunit;
using AskDan.Ingestor.Services;
using AskDan.Ingestor.Models;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Logging;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Collections.Generic;
using global::AskDan.Ingestor.configs;
using global::AskDan.Ingestor.Services;

namespace AskDan.Tests
{


    public class HtmlChunkerTests
    {
        private static ILogger<ChunkerService> CreateLogger()
        {
            var factory = LoggerFactory.Create(builder => builder.AddConsole());
            return factory.CreateLogger<ChunkerService>();
        }

        private static IOptions<IngestionOptions> CreateOptions()
        {
            return Options.Create(new IngestionOptions
            {
                VerboseLogging = false
            });
        }

        private static string CreateTempHtmlFile(string content, string extension = ".html")
        {
            var tempDir = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
            Directory.CreateDirectory(tempDir);
            var path = Path.Combine(tempDir, $"test{extension}");
            File.WriteAllText(path, content);
            return path;
        }

        [Fact]
        public async Task ChunkHtmlFilesAsync_ReturnsChunksForBasicHtml()
        {
            var html = @"<div><h1>Hello</h1></div><section><p>Ask Dan is awesome!</p></section>";
            var filePath = CreateTempHtmlFile(html);

            var directoryPath = Path.GetDirectoryName(filePath);
            if (directoryPath == null)
            {
                throw new InvalidOperationException("Failed to determine the directory path for the temporary file.");
            }

            var chunker = new ChunkerService(CreateLogger(), CreateOptions());
            var chunks = await chunker.ChunkHtmlFilesAsync(directoryPath);

            Assert.NotEmpty(chunks);
            Assert.All(chunks, c => Assert.Equal("html", c.Metadata["ChunkType"]));
            Assert.Contains(chunks, c => c.Text.Contains("<h1>Hello</h1>"));

            Directory.Delete(directoryPath, true);
        }

        [Fact]
        public async Task ChunkHtmlFilesAsync_HandlesEmptyFile()
        {
            var filePath = CreateTempHtmlFile("");

            var directoryPath = Path.GetDirectoryName(filePath);
            if (directoryPath == null)
            {
                throw new InvalidOperationException("Failed to determine the directory path for the temporary file.");
            }

            var chunker = new ChunkerService(CreateLogger(), CreateOptions());
            var chunks = await chunker.ChunkHtmlFilesAsync(directoryPath);

            Assert.Empty(chunks);

            Directory.Delete(directoryPath, true);
        }

        [Fact]
        public async Task ChunkHtmlFilesAsync_SplitsLargeHtmlBlock()
        {
            // Create a huge <div> block
            var longContent = string.Join("\n", Enumerable.Repeat("<p>This is a long paragraph.</p>", 600));
            var html = $"<div>{longContent}</div>";
            var filePath = CreateTempHtmlFile(html);

            var directoryPath = Path.GetDirectoryName(filePath);
            if (directoryPath == null)
            {
                throw new InvalidOperationException("Failed to determine the directory path for the temporary file.");
            }

            var chunker = new ChunkerService(CreateLogger(), CreateOptions());
            var chunks = await chunker.ChunkHtmlFilesAsync(directoryPath);

            var divChunks = chunks.Where(c => c.Text.Contains("<p>This is a long paragraph.</p>")).ToList();

            Assert.True(divChunks.Count > 1);
            Assert.All(divChunks, c => Assert.Equal("html", c.Metadata["ChunkType"]));
            Assert.All(divChunks, c => Assert.True(int.Parse((string)c.Metadata["TokenCount"]) <= 480));

            Directory.Delete(directoryPath, true);
        }

        [Fact]
        public async Task ChunkHtmlFilesAsync_ParsesCshtmlFile()
        {
            var cshtml = @"<div>@model MyModel <h1>@Model.Title</h1></div>";
            var filePath = CreateTempHtmlFile(cshtml, ".cshtml");

            var directoryPath = Path.GetDirectoryName(filePath);
            if (directoryPath == null)
            {
                throw new InvalidOperationException("Failed to determine the directory path for the temporary file.");
            }

            var chunker = new ChunkerService(CreateLogger(), CreateOptions());
            var chunks = await chunker.ChunkHtmlFilesAsync(directoryPath);

            Assert.NotEmpty(chunks);
            Assert.All(chunks, c => Assert.Equal("html", c.Metadata["ChunkType"]));
            Assert.Contains(chunks, c => c.Text.Contains("@model"));

            Directory.Delete(directoryPath, true);
        }
    }

}
