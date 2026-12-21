# AskDan.Ingestor

The ingestion service for [Ask Dan](https://github.com/Dan-Primus/ask-dan). It reads the solutions you configure, splits their source code into chunks, and sends each chunk to [AskDan.Embedder](https://github.com/Dan-Primus/AskDan.Embedder) to be embedded and stored in ChromaDB.

It is an ASP.NET Core (.NET 9) app: a background worker does the ingestion, and a small web interface shows its status and configuration.

## How it works

On startup, and every hour after that, the worker:

1. Loads every `*.json` file in `configs/`.
2. Finds all `.cs` files under each solution's `CodeRootPath`, including subfolders.
3. Creates a chunk for each `public class`, holding up to 800 characters from the start of the declaration.
4. Posts each chunk to the Embedder at `http://localhost:8001/embed`.

More capable chunkers for C#, TypeScript, HTML and documents are already in the code but are [not yet connected to this loop](#chunkers).

## Quick start

### Prerequisites

- [.NET 9 SDK](https://dotnet.microsoft.com/download/dotnet/9.0)
- [AskDan.Embedder](https://github.com/Dan-Primus/AskDan.Embedder#quick-start) running on port 8001

Node.js and Python are only needed for the [TypeScript and document chunkers](#helper-scripts).

### 1. Clone

```bash
git clone https://github.com/Dan-Primus/AskDan.Ingestor.git
cd AskDan.Ingestor
```

### 2. Configure your solutions

**Do this before the first run**, because ingestion begins as soon as the app starts. The files in `AskDan.Ingestor/configs/` are samples with paths from the author's machine. Delete them and add one file per solution:

```json
{
  "SolutionName": "MySolution",
  "CodeRootPath": "C:\\source\\MySolution",
  "ChromaCollection": "MySolutionDB",
  "EmbedApiUrl": "http://localhost:8001/embed"
}
```

### 3. Run

Run from the project folder, because `configs/` is found relative to the current directory:

```bash
cd AskDan.Ingestor
dotnet run
```

### 4. Check it

- <http://localhost:5230/status/healthz> confirms that the service is running.
- <http://localhost:5230/configs> lists the solutions it found.
- <http://localhost:8001/stats> shows how many chunks the Embedder has stored.

## Configuration

### Solution files (`configs/*.json`)

| Setting | Purpose | Used today? |
|---|---|---|
| `SolutionName` | Name shown in logs and on the config page | Yes |
| `CodeRootPath` | Root folder to scan | Yes |
| `ChromaCollection` | Target ChromaDB collection | Display only. All chunks go into the `askdan` collection |
| `EmbedApiUrl` | Embedding endpoint | Display only. `http://localhost:8001` is set in code |

### Application settings (`appsettings.json`)

| Setting | Purpose |
|---|---|
| `IngestionOptions:VerboseLogging` | Logs each file and method as the newer chunkers process it |
| `ConfigDirectory` | Folder read by the `/configs` page. The worker and `/config/reload` always read `configs` |
| `Serilog` | Logging. Writes to the console and to a daily file, `Logs/log-<date>.txt` |
| `SolutionConfig` | Not used. Solutions come from `configs/*.json` |

## Endpoints

| Route | Description |
|---|---|
| `GET /status/healthz` | Health check |
| `GET /configs` | Web page listing the configured solutions |
| `GET /config/reload` | Reads `configs/` and returns the solution count and names. It does not start an ingestion run |
| `GET /swagger` | Swagger UI |
| `GET /weatherforecast` | Left over from the project template |

## Chunkers

All chunkers are in [`ChunkerService.cs`](AskDan.Ingestor/Services/ChunkerService.cs).

| Method | Input | Produces | In the hourly run? |
|---|---|---|---|
| `ChunkCode` | `.cs` | The first 800 characters of each `public class`, found by regular expression | **Yes** |
| `ChunkCode_RoslynAsync` | `.cs` | One chunk per class and one per method, parsed with Roslyn | No |
| `ChunkTypeScriptFileAsync` | One `.ts` file | Classes, methods and functions, parsed with Babel | No |
| `ChunkAngularFilesAsync` | `.ts`, `.html` | Whole files, split when too long | No |
| `ChunkHtmlFilesAsync` | `.html`, `.cshtml` | HTML elements, matched by regular expression | No |
| `ChunkDocFileAsync` | One `.docx` or `.pdf` file | Paragraphs or text blocks | No |

The chunkers not yet in the hourly run split long content at line breaks, aiming for at most 480 tokens per chunk. Two exceptions: Roslyn class chunks are never split, and a single line longer than the limit stays whole. Token counts come from the Embedder's `/count_tokens` endpoint, so it must be running.

`IngestionWorker.IngestFolderAsync` is a first version of a pipeline that combines these chunkers. Nothing calls it yet.

### Chunk format

```json
{
  "id": "CustomerService_CustomerService",
  "text": "public class CustomerService { ... }",
  "metadata": {
    "File": "C:\\source\\MySolution\\CustomerService.cs",
    "ChunkType": "class",
    "Name": "CustomerService"
  }
}
```

IDs combine the file name with the class name, plus the method name and part number where they apply. The newer chunkers also record `TokenCount`, and most add `SplitIndex` and `SplitCount`.

### Helper scripts

| Script | Used by | Setup |
|---|---|---|
| `node_tools/extract_ts_blocks.js` | TypeScript chunker | `npm install` in the repository root |
| `python_tools/doc_ingestor.py` | DOCX and PDF chunker | `pip install pymupdf python-docx transformers` |
| `python_tools/tokenizer.py` | Standalone token counter | `pip install transformers` |

`ChunkerService.cs` refers to the first two by absolute paths on the author's machine. Change `scriptPath` in `ChunkTypeScriptFileAsync` and `ChunkDocFileAsync` before using them.

## Tests

```bash
dotnet test
```

Many of these are integration tests, so start the Embedder first. Without it, the embedding and token count tests fail, tests that rely on splitting long content fail, and the run is much slower. The TypeScript and DOCX tests also need the script paths above corrected and the helper dependencies installed. `ChunkTypeScriptFileAsync_ReturnsExpectedChunks` has its own absolute path to change, in `ChunkerTests.cs`.

## Project layout

```text
AskDan.Ingestor.sln
AskDan.Ingestor/
├── Program.cs         Startup and service registration
├── Services/          Worker, chunkers, Embedder clients, fingerprinting
├── Controllers/       Status and config endpoints
├── Pages/Configs/     Config web page
├── Models/            Chunk and config types
├── configs/           Solution files and the code that loads them
├── node_tools/        TypeScript parser script
└── python_tools/      Document and token scripts
AskDan.Tests/          xUnit tests
```

## Troubleshooting

| Symptom | Likely cause |
|---|---|
| `DirectoryNotFoundException` in the log | A `CodeRootPath` does not exist. This ends the current run, so any solutions after it are skipped until the next hour |
| `Error during ingestion` with a connection error | The Embedder is not running on port 8001 |
| `[TokenCounter Error]` in the console | Same cause. Token counts are reported as `-1` |
| `doc_ingestor.py not found` or `Node script failed` | The script paths in `ChunkerService.cs` still need changing |

After fixing a problem, restart the app to ingest immediately rather than waiting for the next hourly run.

## Known limitations

- **No change detection.** `FingerprintService` is a placeholder, so every chunk is sent again on each run.
- **Edited code is not refreshed.** The Embedder keeps the first version it receives for each ID.
- **IDs can collide.** They leave out the solution and folder, so classes with the same file and class name in different places share an ID, and only the first is stored.
- **Generated code is included.** The scan does not skip `bin/` or `obj/`.

## Related repositories

- [ask-dan](https://github.com/Dan-Primus/ask-dan): project overview and architecture
- [AskDan.Embedder](https://github.com/Dan-Primus/AskDan.Embedder): embedding server, vector store and admin UI
