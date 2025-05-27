using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Xunit;
//using AskDan.Ingestor.Services.Chunker;
using AskDan.Ingestor.Models;
using AskDan.Ingestor.Services;
using AskDan.Tests.AskDan.Tests;
using AskDan.Tests.TestHelpers;
using AskDan.Ingestor.configs;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;


namespace AskDan.Tests.Chunking
{
    public class ChunkerServiceTests: ChunkerServiceTestBase
    {



        [Fact]
        public async Task ChunkCode_Roslyn_ReturnsClassChunk()
        {
            var code = @"public class TestClass { public void SayHello() { } }";
            var tempPath = CreateTempCsFile(code);

            var chunker = new ChunkerService(TestFactory.CreateLogger<ChunkerService>(), TestFactory.CreateOptions());
            var chunks = await chunker.ChunkCode_RoslynAsync(tempPath);

            Directory.Delete(tempPath, true);

            Assert.Contains(chunks, c =>
               c.Metadata.TryGetValue("ChunkType", out var chunkType) && chunkType?.ToString() == "class" &&
               c.Metadata.TryGetValue("Name", out var className) && className?.ToString() == "TestClass"
            );
            
        }

        [Fact]
        public async Task ChunkCode_RoslynAsync_ReturnsMethodChunk()
        {
            // Arrange
            var code = @"namespace DummyNamespace { public class MyClass { public void Run() { int x = 42; } }}";
            var tempPath = CreateTempCsFile(code);

            try
            {
                // Act
                var chunker = new ChunkerService(TestFactory.CreateLogger<ChunkerService>(), TestFactory.CreateOptions());
                var chunks = await chunker.ChunkCode_RoslynAsync(tempPath);

                // Assert
                Assert.Contains(chunks, c =>
                   c.Metadata.TryGetValue("ChunkType", out var chunkType) && chunkType?.ToString() == "method" &&
                   c.Metadata.TryGetValue("Name", out var className) && className?.ToString() == "Run"
                );
            }
            finally
            {
                Directory.Delete(tempPath, true);
            }
        }

        [Fact]
        public async Task ChunkCode_Roslyn_HandlesMultipleClasses()
        {
            var code = @"public class First { } public class Second { }";
            var tempPath = CreateTempCsFile(code);


            var chunker = new ChunkerService(TestFactory.CreateLogger<ChunkerService>(), TestFactory.CreateOptions());
            var chunks = await chunker.ChunkCode_RoslynAsync(tempPath);

            Directory.Delete(tempPath, true);
            int classCount = chunks.Count(c => c.Metadata["ChunkType"] == "class");

            Assert.Equal(2, classCount);
        }

        [Fact]
        public async Task ChunkCode_Roslyn_ReturnsNoChunks_ForEmptyFile()
        {
            var code = string.Empty;
            var tempPath = CreateTempCsFile(code);

            var chunker = new ChunkerService(TestFactory.CreateLogger<ChunkerService>(), TestFactory.CreateOptions());
            var chunks = await chunker.ChunkCode_RoslynAsync(tempPath);

            Directory.Delete(tempPath, true);

            Assert.Empty(chunks);
        }


        [Fact]
        public async Task ChunkCode_ReturnsClassChunk_FromSingleFile()
        {
            // Arrange
            var tempPath = Path.Combine(Path.GetTempPath(), "AskDanChunkTest");
            Directory.CreateDirectory(tempPath);

            var testFilePath = Path.Combine(tempPath, "Sample.cs");
            File.WriteAllText(testFilePath, @"
                using System;
                public class TestClass {
                    public void DoSomething() { Console.WriteLine(""Hello""); }
                }
            ");


            try
            {
                // Act
                var chunker = new ChunkerService(TestFactory.CreateLogger<ChunkerService>(), TestFactory.CreateOptions());
                var chunks = await chunker.ChunkCode_RoslynAsync(tempPath);

                // Assert
                Assert.NotNull(chunks);

                var classChunks = chunks.Where(c => c.Metadata["ChunkType"] == "class").ToList();
                Assert.Single(classChunks);

                var chunk = classChunks.First();
                Assert.Equal("class", chunk.Metadata["ChunkType"]);
                Assert.Contains("TestClass", chunk.Text);
                Assert.True(chunk.Text.Length > 10);
            }
            finally
            {
                // Cleanup
                File.Delete(testFilePath);
                Directory.Delete(tempPath);
            }
        }

        [Fact]
        public async Task ChunkCode_Roslyn_ReturnsMethodChunkWithTokenCount()
        {
            var code = @"public class TokenTestClass { public void LongMethod() { var a = 1; var b = 2; var c = a + b; } }";
            var tempPath = CreateTempCsFile(code);

            var chunker = new ChunkerService(TestFactory.CreateLogger<ChunkerService>(), TestFactory.CreateOptions());
            var chunks = await chunker.ChunkCode_RoslynAsync(tempPath);

            Directory.Delete(tempPath, true);

            var methodChunk = chunks.FirstOrDefault(c =>
                c.Metadata.TryGetValue("ChunkType", out var chunkType) && chunkType?.ToString() == "method" &&
                c.Metadata.TryGetValue("Name", out var name) && name?.ToString() == "LongMethod"
            );

            Assert.NotNull(methodChunk);
            Assert.True(methodChunk.Metadata.Count > 0);
        }

        // Fix for CS1955: Non-invocable member 'Chunk.Metadata' cannot be used like a method.
        // Fix for CS0252: Possible unintended reference comparison; to get a value comparison, cast the left hand side to type 'string'.

        [Fact]
        public async Task ChunkCode_Roslyn_SplitsLongMethodsIntoMultipleChunks()
        {
            // Create a fake method with 100+ lines to exceed 480 tokens
            var methodBody = string.Join("\n", Enumerable.Range(0, 200).Select(i => $"var x{i} = {i};"));
            var code = $@"public class SplitTest {{ public void VeryLongMethod() {{ {methodBody} }} }}";

            var tempPath = CreateTempCsFile(code);
            var chunker = new ChunkerService(TestFactory.CreateLogger<ChunkerService>(), TestFactory.CreateOptions());
            var chunks = await chunker.ChunkCode_RoslynAsync(tempPath);
            Directory.Delete(tempPath, true);

            var splitChunks = chunks
                .Where(c => c.Metadata["ChunkType"]?.ToString() == "method" && c.Metadata["Name"]?.ToString() == "VeryLongMethod")
                .OrderBy(c => int.Parse(c.Metadata["SplitIndex"].ToString()))
                .ToList();

            Assert.True(splitChunks.Count > 1);  // confirm splitting occurred

            foreach (var chunk in splitChunks)
            {
                Assert.True(chunk.Metadata.Count <= 480);
            }

            var totalCount = int.Parse(splitChunks[0].Metadata["SplitCount"].ToString());
            Assert.All(splitChunks, c => Assert.Equal(totalCount.ToString(), c.Metadata["SplitCount"]));
        }

        [Fact]
        public async Task ChunkCode_Roslyn_CreatesBothClassAndMethodChunks()
        {
            var code = @"public class HelloWorld { public void SayHi() { Console.WriteLine(""Hi""); } }";
            var tempPath = CreateTempCsFile(code);
            var chunker = new ChunkerService(TestFactory.CreateLogger<ChunkerService>(), TestFactory.CreateOptions());
            var chunks = await chunker.ChunkCode_RoslynAsync(tempPath);
            Directory.Delete(tempPath, true);

            Assert.Contains(chunks, c =>
                c.Metadata.TryGetValue("ChunkType", out var chunkType) && chunkType?.ToString() == "class" &&
                c.Metadata.TryGetValue("Name", out var className) && className?.ToString() == "HelloWorld"
            );

            Assert.Contains(chunks, c =>
                c.Metadata.TryGetValue("ChunkType", out var chunkType) && chunkType?.ToString() == "method" &&
                c.Metadata.TryGetValue("Name", out var methodName) && methodName?.ToString() == "SayHi"
            );
 
        }


        [Fact]
        public async Task ChunkTypeScriptFileAsync_ReturnsExpectedChunks()
        {
            // Arrange
            var tempDir = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
            Directory.CreateDirectory(tempDir);
            var tsFilePath = "D:\\Users\\DanPR\\Documents\\Projects\\AskDan.Ingestor\\AskDan.Ingestor\\node_tools\\sample.component.ts";

            try
            {
                var chunker = new ChunkerService(TestFactory.CreateLogger<ChunkerService>(), TestFactory.CreateOptions());

                // Act
                var chunks = await chunker.ChunkTypeScriptFileAsync(tsFilePath);

                // Assert
                Assert.NotNull(chunks);
                Assert.NotEmpty(chunks);

                // Check at least 1 class, 1 method, 1 function
                Assert.Contains(chunks, c =>
                    c.Metadata.TryGetValue("ChunkType", out var chunkType) && chunkType?.ToString() == "ts-class" &&
                    c.Metadata.TryGetValue("Name", out var className) && className?.ToString() == "SampleComponent"
                );
                Assert.Contains(chunks, c =>
                    c.Metadata.TryGetValue("ChunkType", out var chunkType) && chunkType?.ToString() == "ts-method" &&
                    c.Metadata.TryGetValue("Name", out var methodName) && methodName?.ToString() == "ngOnInit"
                );
                Assert.Contains(chunks, c =>
                    c.Metadata.TryGetValue("ChunkType", out var chunkType) && chunkType?.ToString() == "ts-function" &&
                    c.Metadata.TryGetValue("Name", out var functionName) && functionName?.ToString() == "globalHelper"
                );
            }
            finally
            {
                // Cleanup
                Directory.Delete(tempDir, true);
            }
        }

        [Fact]
        public async Task ChunkTypeScriptFileAsync_ReturnsEmptyForEmptyFile()
        {
            var code = ""; // empty .ts
            var tempPath = CreateTempFile("sample.ts", code);

            var chunker = new ChunkerService(TestFactory.CreateLogger<ChunkerService>(), TestFactory.CreateOptions());
            var chunks = await chunker.ChunkTypeScriptFileAsync(tempPath);

            Assert.Empty(chunks);
        }

        [Fact]
        public async Task ChunkTypeScriptFileAsync_ParsesTopLevelFunctionOnly()
        {
            var code = @"function greet() { console.log('hi'); }";
            var tempPath = CreateTempFile("greet.ts", code);

            var chunker = new ChunkerService(TestFactory.CreateLogger<ChunkerService>(), TestFactory.CreateOptions());
            var chunks = await chunker.ChunkTypeScriptFileAsync(tempPath);

            Assert.Single(chunks);
            Assert.Equal("ts-function", chunks[0].Metadata["ChunkType"]);
            Assert.Equal("greet", chunks[0].Metadata["Name"]);
        }


        [Fact]
        public async Task ChunkTypeScriptFileAsync_SplitsLongMethods()
        {
            var longBody = string.Join("\n", Enumerable.Repeat("console.log('hello');", 300));
            var code = $@"
        export class BigComponent {{
            longMethod() {{
                {longBody}
            }}
        }}";

            var tempPath = CreateTempFile("big.ts", code);

            var chunker = new ChunkerService(TestFactory.CreateLogger<ChunkerService>(), TestFactory.CreateOptions());
            var chunks = await chunker.ChunkTypeScriptFileAsync(tempPath);

            var splitChunks = chunks.Where(c =>
                c.Metadata.TryGetValue("Name", out var name) && name?.ToString() == "longMethod"
            ).ToList();

            Assert.True(splitChunks.Count > 1);
            Assert.All(splitChunks, c =>
            {
                Assert.True(c.Metadata.TryGetValue("ChunkType", out var chunkType));
                Assert.Equal("ts-method", chunkType?.ToString());
            });
        }



        public static string CreateTempCsFile(string code)
        {
            var tempDir = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
            Directory.CreateDirectory(tempDir);
            File.WriteAllText(Path.Combine(tempDir, "TestFile.cs"), code);
            return tempDir;
        }

        public static string CreateTempFile(string fileName, string content)
        {
            var dir = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
            Directory.CreateDirectory(dir);
            var path = Path.Combine(dir, fileName);
            File.WriteAllText(path, content);
            return path;
        }

        //public static ILogger<ChunkerService> CreateLogger()
        //{
        //    var loggerFactory = LoggerFactory.Create(builder => builder.AddConsole());
        //    return loggerFactory.CreateLogger<ChunkerService>();
        //}

        //public static IOptions<IngestionOptions> CreateOptions()
        //{
        //    return Microsoft.Extensions.Options.Options.Create(new IngestionOptions
        //    {
        //        VerboseLogging = false
        //    });
        //}
    }
}
