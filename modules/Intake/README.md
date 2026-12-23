# Module 1 · Intake

Receives a claim (form fields + files) with one HTTP request, stores the files in Blob Storage and the claim in Cosmos DB, and answers `202 Accepted` with a `claimId`. Spec: `aegis-docs/specs/01-intake.md`.

## Projects

| Project | What it does | References | Used by |
|---|---|---|---|
| `Aegis.Intake` | **Logic**, pure C#: file rules (`FileValidator`), `FileId`, `ClaimIds`, the ports `IFileStore` / `IClaimStore`, and `SubmitClaimHandler` | Contracts only | Intake.Functions, Intake.Tests |
| `Aegis.Intake.Functions` | **Host** (Azure Functions): the HTTP door `POST /api/claims`, the adapters `BlobFileStore` / `CosmosClaimStore`, wiring in `Program.cs` | Aegis.Intake + Azure SDKs | nobody (it runs) |
| `Aegis.Intake.Tests` | xUnit tests for the logic, with in-memory fakes, no Azure | Aegis.Intake | `dotnet test` |
| `Aegis.Intake.Client` | **The window (D.9)** for other modules: `AddClaimReader(...)` registers an `IClaimReader` that reads claims from Cosmos. Everything else in it is `internal` | Contracts + Cosmos SDK | hosts of modules 2, 3, 5, 7 |

```
            other modules (2, 3, 5, 7)
                    │ IClaimReader (Contracts)
                    ▼
  HTTP ──► Intake.Functions ──► Intake (logic) ──► ports ──► adapters ──► Blob, Cosmos "claims"
                                                                              ▲
                                   Intake.Client (read only) ─────────────────┘
```

## Folders (same pattern in every module)

| Folder | Role |
|---|---|
| `Models/` | records of the module (`SubmitClaimRequest`) |
| `Rules/` | pure rules without ports (`FileValidator`, `FileId`, `ClaimIds`) |
| `Ports/` | what the logic needs from outside (`IFileStore`, `IClaimStore`) |
| `Handlers/` | the use case that ties it together (`SubmitClaimHandler`) |
| `Functions/Triggers/` | the doors: HTTP or queue triggers (`SubmitClaimFunction`) |
| `Functions/Adapters/` | implementations of the ports with Azure SDKs |

The namespace follows the folder, e.g. `Aegis.Intake.Ports`.

`IClaimReader.CountOtherClaimsWithFileAsync` (for module 5) is a cross-partition query over `claims` that returns only a number: the agent learns that the same file exists in other claims, nothing about them.

## Data it owns

- Blob container `claims`: `claims/{claimId}/{fileId}.pdf` (original files, 1.2, 1.15)
- Cosmos container `claims` (partition key `/claimId`): one `Claim` document and one `step` document per claim

## Run locally

See the "Commands" section in the repo's `CLAUDE.md`; manual tests: Bruno collection in `bruno/`.
