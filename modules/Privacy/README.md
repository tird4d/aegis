# Module 3 · Privacy layer

Takes a `claim-read` message from the queue and replaces all personal data in the markdown of every file and in the form description with tokens like `[PERSON_1]`. From here on no LLM sees raw text (P.2). Spec: `aegis-docs/specs/04-privacy.md`.

## Projects

| Project | What it does | References | Used by |
|---|---|---|---|
| `Aegis.Privacy` | **Logic**, pure C#: `RedactClaimHandler`, the detection and token rules, the ports | Contracts only | Privacy.Functions, Privacy.Tests |
| `Aegis.Privacy.Functions` | **Host** (Azure Functions): queue trigger + adapters (Language PII, Blob, Cosmos) | Aegis.Privacy, Aegis.Intake.Client, Aegis.Reading.Client, Azure SDKs | nobody (it runs) |
| `Aegis.Privacy.Tests` | xUnit tests with in-memory fakes, no Azure | Aegis.Privacy | `dotnet test` |
| `Aegis.Privacy.Client` | **Window** of module 3 (D.9): `AddRedactedResults(...)` registers `IRedactedResults` (safe files, safe text, form). It has no way to read `pii-vault` | Contracts, Cosmos, Blobs | Modules 4, 5 |

`AddPiiVaultReader(...)` in the same project registers the **separate** window `IPiiVaultReader` (token → real value). Only module 7 calls it, to render the letter for a human (7.3).

## Folders

| Folder | Files |
|---|---|
| `Models/` | `PiiEntity` (one finding: type, position, source), `PiiVault`. The published shapes `SafeFileRecord` and `FormContext` live in Contracts |
| `Rules/` | the three layers and what comes after them, in this order: |
| | `KnownEntities` (layer 1: values from the claim form), `RegexDetector` (layer 2: email, phone, IBAN, tax id; company names to keep) |
| | `EntityMerger` (3.5: company names kept, biggest wins), `Tokenizer` (3.7: same person → same token), `LeakGuard` (3.9: fail closed), `Chunker` (3.4: ≤ 5,000 characters for Language) |
| `Ports/` | `IPiiDetector` (layer 3: Language PII), `ISafeStore` (Blob), `IContextStore` (Cosmos), `IVaultStore` (Cosmos) |
| `Handlers/` | `RedactClaimHandler`: step done? → claim + readable files → redact all in memory → store vault, files, form, step |

It reads the claim through `IClaimReader` (module 1) and the read files through `IReadResults` (module 2), the windows of D.9.

## Data it owns

- Blob container `claims-safe`: `{claimId}/{fileId}.md` (markdown with tokens; the only text later modules read)
- Cosmos container `contexts` (partition key `/claimId`): one `file` document per file (`id = fileId`), one `form` document, one `step` document
- Cosmos container `pii-vault` (partition key `/claimId`): one `vault` document per claim with all token ↔ value entries. The most sensitive data of the system
