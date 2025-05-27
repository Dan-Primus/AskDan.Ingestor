using AskDan.Ingestor.Services;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using AskDan.Tests.Chunking;
using NPOI.XWPF.UserModel;
using AskDan.Tests.TestHelpers;

namespace AskDan.Tests
{
    public class DocChunkerTests
    {
        [Fact]
        public async Task ChunkDocFileAsync_ExtractsChunksFromDocx()
        {
            var paragraphs = new[]
            {
                "This is the first paragraph. It introduces the topic.",
                "This is the second paragraph, containing more details.",
                "Ask Dan is awesome and analyzes documents dynamically."
            };

            var filePath = CreateSampleDocxFile(paragraphs);

            var chunker = new ChunkerService(TestFactory.CreateLogger<ChunkerService>(), TestFactory.CreateOptions());
            var chunks = await chunker.ChunkDocFileAsync(filePath);

            Assert.NotNull(chunks);
            Assert.True(chunks.Count >= paragraphs.Length); // may split paragraphs
            Assert.All(chunks, c => Assert.StartsWith("doc-docx", (string?)c.Metadata["ChunkType"]));


            var directoryPath = Path.GetDirectoryName(filePath);
            if (directoryPath != null)
            {
                Directory.Delete(directoryPath, true);
            }

        }

        private static string CreateSampleDocxFile(string[] paragraphs)
        {
            var dir = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
            Directory.CreateDirectory(dir);
            var filePath = Path.Combine(dir, "test.docx");

            using (var ms = new MemoryStream())
            {
                var doc = new XWPFDocument(); // From NPOI.XWPF
                foreach (var para in paragraphs)
                {
                    var p = doc.CreateParagraph();
                    var run = p.CreateRun();
                    run.SetText(para);
                }

                using (var fs = new FileStream(filePath, FileMode.Create))
                {
                    doc.Write(fs);
                }
            }

            return filePath;
        }


    }
}
