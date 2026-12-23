# Module 4 · Fact extraction

Takes a `claim-redacted` message from the queue. For every safe file an LLM first classifies the document, then extracts the fields of that type with a strict schema; C# checks every value against its quote (grounding) and builds `ClaimFacts`. First module that calls an LLM, only with tokenized text (P.2). Spec: `aegis-docs/specs/05-fact-extraction.md`.

## Projects

| Project | What it does | References | Used by |
|---|---|---|---|
| `Aegis.Extraction` | **Logic**, pure C#: models, prompts, rules, `ExtractFactsHandler`, the ports | Contracts only | Extraction.Functions, Extraction.Tests |
| `Aegis.Extraction.Functions` | **Host** (Azure Functions): queue trigger + adapters (`ChatLlmClient` = IChatClient + Azure OpenAI, Cosmos) | Aegis.Extraction, Aegis.Privacy.Client, Aegis.Reading.Client, Microsoft.Extensions.AI, Azure SDKs | nobody (it runs) |
| `Aegis.Extraction.Tests` | xUnit tests with a fake LLM (no tokens, no cost) | Aegis.Extraction | `dotnet test` |
| `Aegis.Extraction.Client` | **Window** of module 4 (D.9): `AddExtractionResults(...)` registers `IExtractionResults` (point read of the `facts` document) | Contracts, Cosmos | Module 5 · Agent |

## Folders

| Folder | Files |
|---|---|
| `Models/` | `Classification` (internal: answer of the classify call). The published shapes `DocumentType`, `Fact<T>`, `DocumentFacts`, `FileExtraction`, `ClaimFacts` + `FormFacts` live in Contracts (spec 06, T6.2) |
| `Prompts/` | `classify.md`, `invoice.md` (also estimates), `receipt.md`, `police_report.md`: embedded in the DLL (4.13) |
| `Rules/` | `PromptLibrary` (load prompt, version = name@sha256[..8], build the request with delimiters), `Grounding` (4.11: quote must be in the safe text), `FactsBuilder` (sums, no LLM) |
| `Ports/` | `ILlmClient` + `LlmRequest` (the only input an LLM gets: instructions + safe text, 3.14) + `LlmResult<T>` (answer, model, tokens); `IExtractionStore` (Cosmos) |
| `Handlers/` | `ExtractFactsHandler`: step done? → each safe file: classify → extract → grounding → save; photos from module 2 → `ClaimFacts` → step |

It reads module 3 through `IRedactedResults` (safe text and form, never the vault) and module 2 through `IReadResults` (only to count photos), the windows of D.9.

## Data it owns

- Cosmos container `extractions` (partition key `/claimId`): one `file` document per file (`id = fileId`), one `facts` document, one `step` document (4.14)
