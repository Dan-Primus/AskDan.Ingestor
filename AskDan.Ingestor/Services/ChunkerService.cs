using AskDan.Ingestor.Models;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.CSharp;
using System.Text.RegularExpressions;
using Microsoft.CodeAnalysis;
using Microsoft.Extensions.Logging;
using AskDan.Ingestor.configs;
using Microsoft.Extensions.Options;
using Serilog.Core;
using System.Text;
using System.Diagnostics;
using System.Text.Json;

namespace AskDan.Ingestor.Services
{
    public class ChunkerService
    {
        private readonly ILogger<ChunkerService> _logger;
        private readonly IngestionOptions _options;

        public ChunkerService(ILogger<ChunkerService> logger, IOptions<IngestionOptions> options) // <-- inject logger
        {
            _logger = logger;
            _options = options.Value;
        }

        public async Task<List<Chunk>> ChunkCode_RoslynAsync(string codeRootPath)
        {
            _logger.LogInformation("ChunkCode_Roslyn has started successfully.");
            var chunks = new List<Chunk>();
            var tokenCounter = new TokenCounter(); // FastAPI mode

            foreach (var file in Directory.GetFiles(codeRootPath, "*.cs", SearchOption.AllDirectories))
            {
                if (_options.VerboseLogging)
                    _logger.LogInformation($"Processing file: {file}");

                var code = File.ReadAllText(file);
                var tree = CSharpSyntaxTree.ParseText(code);
                var root = tree.GetCompilationUnitRoot();

                var classNodes = root.DescendantNodes().OfType<ClassDeclarationSyntax>();
                foreach (var classNode in classNodes)
                {
                    var className = classNode.Identifier.Text;
                    var classText = classNode.NormalizeWhitespace().ToFullString();

                    int classTokenCount = await tokenCounter.GetTokenCountAsync(classText);

                    chunks.Add(new Chunk
                    {
                        Id = $"{Path.GetFileNameWithoutExtension(file)}_{className}",
                        Text = classText,
                        Metadata = new Dictionary<string, object>
                        {
                            ["File"] = file,
                            ["ChunkType"] = "class",
                            ["Name"] = className,
                            ["TokenCount"] = classTokenCount.ToString()
                        }
                    });

                    var methodNodes = classNode.DescendantNodes().OfType<MethodDeclarationSyntax>();
                    foreach (var methodNode in methodNodes)
                    {
                        var methodName = methodNode.Identifier.Text;
                        var methodText = methodNode.NormalizeWhitespace().ToFullString();

                        int methodTokenCount = await tokenCounter.GetTokenCountAsync(methodText);

                        if (_options.VerboseLogging)
                            _logger.LogInformation($"   → Found method: {methodName} (tokens: {methodTokenCount})");

                        if (methodTokenCount <= 480)
                        {
                            chunks.Add(new Chunk
                            {
                                Id = $"{Path.GetFileNameWithoutExtension(file)}_{className}_{methodName}",
                                Text = methodText,
                                Metadata = new Dictionary<string, object >
                                {
                                    ["File"] = file,
                                    ["ChunkType"] = "method",
                                    ["Class"] = className,
                                    ["Name"] = methodName,
                                    ["TokenCount"] = methodTokenCount.ToString(),
                                    ["SplitIndex"] = "0",
                                    ["SplitCount"] = "1"
                                }
                            });
                        }
                        else
                        {
                            var splits = await SplitByTokenCountAsync(methodText, 480, tokenCounter);
                            for (int i = 0; i < splits.Count; i++)
                            {
                                var split = splits[i];
                                int splitTokenCount = await tokenCounter.GetTokenCountAsync(split);

                                chunks.Add(new Chunk
                                {
                                    Id = $"{Path.GetFileNameWithoutExtension(file)}_{className}_{methodName}_{i + 1}",
                                    Text = split,
                                    Metadata = new Dictionary<string, object >
                                    {
                                        ["File"] = file,
                                        ["ChunkType"] = "method",
                                        ["Class"] = className,
                                        ["Name"] = methodName,
                                        ["TokenCount"] = splitTokenCount.ToString(),
                                        ["SplitIndex"] = i.ToString(),
                                        ["SplitCount"] = splits.Count.ToString()
                                    }
                                });
                            }
                        }
                    }
                }
            }

            if (_options.VerboseLogging)
                _logger.LogInformation($"Total chunks created: {chunks.Count}");

            return chunks;
        }
        public async Task<List<Chunk>> ChunkAngularFilesAsync(string rootPath)
        {
            var chunks = new List<Chunk>();
            var tokenCounter = new TokenCounter(); // FastAPI-based counter

            foreach (var file in Directory.GetFiles(rootPath, "*.*", SearchOption.AllDirectories)
                                          .Where(f => f.EndsWith(".ts") || f.EndsWith(".html")))
            {
                var text = File.ReadAllText(file);
                var filename = Path.GetFileName(file);

                int tokenCount = await tokenCounter.GetTokenCountAsync(text);
                if (_options.VerboseLogging)
                    _logger.LogInformation($"Angular file: {filename} → {tokenCount} tokens");

                if (tokenCount <= 480)
                {
                    chunks.Add(new Chunk
                    {
                        Id = $"{Path.GetFileNameWithoutExtension(file)}",
                        Text = text,
                        Metadata = new Dictionary<string, object>
                        {
                            ["File"] = file,
                            ["ChunkType"] = "angular",
                            ["Name"] = filename,
                            ["TokenCount"] = tokenCount.ToString(),
                            ["SplitIndex"] = "0",
                            ["SplitCount"] = "1"
                        }
                    });
                }
                else
                {
                    var splits = await SplitByTokenCountAsync(text, 480, tokenCounter);
                    for (int i = 0; i < splits.Count; i++)
                    {
                        int splitTokenCount = await tokenCounter.GetTokenCountAsync(splits[i]);

                        chunks.Add(new Chunk
                        {
                            Id = $"{Path.GetFileNameWithoutExtension(file)}_{i + 1}",
                            Text = splits[i],
                            Metadata = new Dictionary<string, object>
                            {
                                ["File"] = file,
                                ["ChunkType"] = "angular",
                                ["Name"] = filename,
                                ["TokenCount"] = splitTokenCount.ToString(),
                                ["SplitIndex"] = i.ToString(),
                                ["SplitCount"] = splits.Count.ToString()
                            }
                        });
                    }
                }
            }

            _logger.LogInformation($"Total Angular chunks: {chunks.Count}");
            return chunks;
        }

        public async Task<List<Chunk>> ChunkTypeScriptFileAsync(string filePath)
        {
            var chunks = new List<Chunk>();
            var tokenCounter = new TokenCounter();

            string scriptPath = @"D:\Users\DanPR\Documents\Projects\AskDan.Ingestor\AskDan.Ingestor\node_tools\extract_ts_blocks.js";

            var psi = new ProcessStartInfo
            {
                FileName = "node",
                Arguments = $"\"{scriptPath}\" \"{filePath}\"",
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true
            };

            using var process = Process.Start(psi);
            string output = await process.StandardOutput.ReadToEndAsync();
            string error = await process.StandardError.ReadToEndAsync();
            await process.WaitForExitAsync();

            if (process.ExitCode != 0)
            {
                _logger.LogError($"Node script failed: {error}");
                return chunks;
            }

            List<TsBlock> blocks;
            try
            {
                blocks = JsonSerializer.Deserialize<List<TsBlock>>(output, new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true
                });
            }
            catch (Exception ex)
            {
                _logger.LogError($"Failed to parse TypeScript block JSON: {ex.Message}");
                return chunks;
            }

            foreach (var block in blocks)
            {
                int tokenCount = await tokenCounter.GetTokenCountAsync(block.Code);

                if (tokenCount <= 480)
                {
                    chunks.Add(new Chunk
                    {
                        Id = $"{Path.GetFileNameWithoutExtension(filePath)}_{block.Type}_{block.Name}",
                        Text = block.Code,
                        Metadata = new Dictionary<string, object>
                        {
                            ["File"] = filePath,
                            ["ChunkType"] = $"ts-{block.Type}",
                            ["Name"] = block.Name,
                            ["TokenCount"] = tokenCount.ToString(),
                            ["SplitIndex"] = "0",
                            ["SplitCount"] = "1"
                        }
                    });
                }
                else
                {
                    var splits = await ChunkerService.SplitByTokenCountAsync(block.Code, 480, tokenCounter);
                    for (int i = 0; i < splits.Count; i++)
                    {
                        int splitTokenCount = await tokenCounter.GetTokenCountAsync(splits[i]);

                        chunks.Add(new Chunk
                        {
                            Id = $"{Path.GetFileNameWithoutExtension(filePath)}_{block.Type}_{block.Name}_{i + 1}",
                            Text = splits[i],
                            Metadata = new Dictionary<string, object>
                            {
                                ["File"] = filePath,
                                ["ChunkType"] = $"ts-{block.Type}",
                                ["Name"] = block.Name,
                                ["TokenCount"] = splitTokenCount.ToString(),
                                ["SplitIndex"] = i.ToString(),
                                ["SplitCount"] = splits.Count.ToString()
                            }
                        });
                    }
                }
            }

            return chunks;
        }

        public async Task<List<Chunk>> ChunkHtmlFilesAsync(string rootPath)
        {
            var chunks = new List<Chunk>();
            var tokenCounter = new TokenCounter();

            foreach (var file in Directory.GetFiles(rootPath, "*.*", SearchOption.AllDirectories)
                                          .Where(f => f.EndsWith(".html") || f.EndsWith(".cshtml")))
            {
                var html = File.ReadAllText(file);
                var fileName = Path.GetFileName(file);

                // Split by top-level HTML tags or sections
                var matches = Regex.Matches(html, @"<[^/!][^>]*?>.*?</[^>]+?>", RegexOptions.Singleline | RegexOptions.IgnoreCase);

                if (matches.Count == 0)
                {
                    // Fallback: treat entire file as one chunk
                    matches = Regex.Matches(html, @".+", RegexOptions.Singleline);
                }

                int sectionIndex = 0;

                foreach (Match match in matches)
                {
                    var block = match.Value;
                    int tokenCount = await tokenCounter.GetTokenCountAsync(block);

                    if (tokenCount <= 480)
                    {
                        chunks.Add(new Chunk
                        {
                            Id = $"{Path.GetFileNameWithoutExtension(file)}_html_{sectionIndex}",
                            Text = block,
                            Metadata = new Dictionary<string, object>
                            {
                                ["File"] = file,
                                ["ChunkType"] = "html",
                                ["Name"] = fileName,
                                ["TokenCount"] = tokenCount.ToString(),
                                ["SplitIndex"] = "0",
                                ["SplitCount"] = "1"
                            }
                        });
                    }
                    else
                    {
                        var splits = await ChunkerService.SplitByTokenCountAsync(block, 480, tokenCounter);
                        for (int i = 0; i < splits.Count; i++)
                        {
                            int splitTokens = await tokenCounter.GetTokenCountAsync(splits[i]);
                            chunks.Add(new Chunk
                            {
                                Id = $"{Path.GetFileNameWithoutExtension(file)}_html_{sectionIndex}_{i + 1}",
                                Text = splits[i],
                                Metadata = new Dictionary<string, object>
                                {
                                    ["File"] = file,
                                    ["ChunkType"] = "html",
                                    ["Name"] = fileName,
                                    ["TokenCount"] = splitTokens.ToString(),
                                    ["SplitIndex"] = i.ToString(),
                                    ["SplitCount"] = splits.Count.ToString()
                                }
                            });
                        }
                    }

                    sectionIndex++;
                }
            }

            _logger.LogInformation($"Total HTML chunks: {chunks.Count}");
            return chunks;
        }

        public async Task<List<Chunk>> ChunkDocFileAsync(string filePath)
        {
            var chunks = new List<Chunk>();
            var tokenCounter = new TokenCounter();

            //string scriptPath = Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "python_tools", "doc_ingestor.py");
            string scriptPath = "D:\\Users\\DanPR\\Documents\\Projects\\AskDan.Ingestor\\AskDan.Ingestor\\python_tools\\doc_ingestor.py";
            string fullScriptPath = Path.GetFullPath(scriptPath);

            if (!File.Exists(fullScriptPath))
            {
                _logger.LogError($"doc_ingestor.py not found at: {fullScriptPath}");
                return chunks;
            }

            var psi = new ProcessStartInfo
            {
                FileName = "python",
                Arguments = $"\"{fullScriptPath}\" \"{filePath}\"",
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true
            };

            using var process = Process.Start(psi);
            string output = await process.StandardOutput.ReadToEndAsync();
            string error = await process.StandardError.ReadToEndAsync();
            await process.WaitForExitAsync();

            if (process.ExitCode != 0)
            {
                _logger.LogError($"Python doc_ingestor.py failed: {error}");
                return chunks;
            }

            try
            {
                var parsed = JsonSerializer.Deserialize<List<DocChunkResult>>(output, new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true
                });

                foreach (var item in parsed)
                {
                    chunks.Add(new Chunk
                    {
                        Id = $"{Path.GetFileNameWithoutExtension(filePath)}_{item.Type}_{item.ChunkIndex}",
                        Text = item.Text,
                        Metadata = new Dictionary<string, object>
                        {
                            ["File"] = filePath,
                            ["ChunkType"] = $"doc-{item.Type}",
                            ["TokenCount"] = item.TokenCount.ToString(),
                            ["SplitIndex"] = item.ChunkIndex.ToString(),
                            ["SplitCount"] = item.SplitCount.ToString()
                        }
                    });
                }
            }
            catch (Exception ex)
            {
                _logger.LogError($"Failed to parse output from doc_ingestor.py: {ex.Message}");
            }

            return chunks;
        }


        public List<Chunk> ChunkCode(string codeRootPath)
        {
            var chunks = new List<Chunk>();

            foreach (var file in Directory.GetFiles(codeRootPath, "*.cs", SearchOption.AllDirectories))
            {
                var content = File.ReadAllText(file);

                var classMatches = Regex.Matches(content, @"public\s+class\s+(\w+)");
                foreach (Match match in classMatches)
                {
                    var className = match.Groups[1].Value;
                    var start = match.Index;
                    var length = Math.Min(800, content.Length - start); // limit size
                    var snippet = content.Substring(start, length);

                    chunks.Add(new Chunk
                    {
                        Id = $"{Path.GetFileNameWithoutExtension(file)}_{className}",
                        Text = snippet,
                        Metadata = new Dictionary<string, object>
                        {
                            ["File"] = file,
                            ["ChunkType"] = "class",
                            ["Name"] = className
                        }
                    });
                }
            }

            return chunks;
        }

        public static async Task<List<string>> SplitByTokenCountAsync(string input, int maxTokens, TokenCounter counter)
        {
            var lines = input.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
            var chunks = new List<string>();
            var currentChunk = new StringBuilder();
            int currentTokenCount = 0;

            foreach (var line in lines)
            {
                int lineTokens = await counter.GetTokenCountAsync(line);

                if (currentTokenCount + lineTokens > maxTokens && currentChunk.Length > 0)
                {
                    chunks.Add(currentChunk.ToString());
                    currentChunk.Clear();
                    currentTokenCount = 0;
                }

                currentChunk.AppendLine(line);
                currentTokenCount += lineTokens;
            }

            if (currentChunk.Length > 0)
            {
                chunks.Add(currentChunk.ToString());
            }

            return chunks;
        }
    }
}
