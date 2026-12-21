# Module 2 · Document reading

Takes a `claim-received` message from the queue, reads every file of the claim with Content Understanding (`prebuilt-layout`, no LLM), stores the text as markdown in Blob Storage and one metadata document per file in Cosmos. Spec: `aegis-docs/specs/02-document-reading.md`.

## Projects

| Project | What it does | References | Used by |
|---|---|---|---|
| `Aegis.Reading` | **Logic**, pure C#: `ReadDocumentsHandler`, the rule `TextQuality`, the ports | Contracts only | Reading.Functions, Reading.Tests |
| `Aegis.Reading.Functions` | **Host** (Azure Functions): queue trigger + adapters (T2.5) | Aegis.Reading, Aegis.Intake.Client, Azure SDKs | nobody (it runs) |
| `Aegis.Reading.Tests` | xUnit tests with in-memory fakes, no Azure | Aegis.Reading | `dotnet test` |

## Folders

| Folder | Files |
|---|---|
| `Models/` | `DocumentRecord` (one per file), `ReadOutcome` (Ok, NoText, LowQuality, Unreadable) |
| `Rules/` | `TextQuality`: markdown → NoText / LowQuality / Ok |
| `Ports/` | `ILayoutAnalyzer` (Content Understanding), `IReadStore` (Blob), `IDocumentStore` (Cosmos) |
| `Handlers/` | `ReadDocumentsHandler`: step done? → files not read yet → read (max 3 at once) → step |

It reads the claim **only** through `IClaimReader`, the window of module 1 (D.9).

## Data it owns

- Blob container `claims-read`: `{claimId}/{fileId}.md` (markdown, still with raw PII). It only **reads** the originals in `claims` (module 1)
- Cosmos container `documents` (partition key `/claimId`): one `DocumentRecord` per file (`id = fileId`) and one `step` document
