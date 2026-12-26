# Contracts

Shared types that more than one module needs. **No Azure packages, and no logic, except the two small shared rules in `Rules/`.** Every project may reference it.

| File | What it is | Owner (who decides its shape) |
|---|---|---|
| `Models/Claim.cs` | The claim as module 1 publishes it: `Claim`, `Claimant`, `ClaimFile` | Module 1 · Intake |
| `Models/ClaimStep.cs` | Step document: "module N is done for this claim" (`Completed` / `NeedsAttention`) (D.7) | All modules (same shape) |
| `Models/PerilType.cs` | Water, Theft, Fire | Module 1 · Intake |
| `Models/DocumentRecord.cs`, `Models/ReadOutcome.cs` | One read file as module 2 publishes it (outcome Ok, NoText, LowQuality, Unreadable) | Module 2 · Reading |
| `Messages/ClaimReceived.cs` | Queue message `claim-received`: only IDs, no data (Q.4) | Module 1 · Intake |
| `Json/AegisJson.cs` | The one JSON format for all stored documents (camelCase, enums as text) | All modules |
| `CosmosNames.cs` | The name of the shared Cosmos database, as a constant (I.28). Container names stay in the module that owns the container | All modules |
| `Readers/IClaimReader.cs` | The "window" of module 1: other modules read a claim only through it (D.9). `CountOtherClaimsWithFileAsync` returns only a number (risk signal, 6.5) | Module 1 · Intake |
| `Readers/IClaimFileReader.cs` | A **separate** window of module 1: the original files with raw personal data. Only module 7 registers it (spec 10) | Module 1 · Intake |
| `Readers/IClaimList.cs` | A **separate** window of module 1: all claims, so the work queue also shows a claim that got stuck. Only module 7 registers it (spec 10) | Module 1 · Intake |
| `Readers/IReadResults.cs` | The window of module 2: files of a claim and their markdown (D.9) | Module 2 · Reading |
| `Models/SafeFileRecord.cs`, `Models/FormContext.cs` | One redacted file and the form without personal data, as module 3 publishes them | Module 3 · Privacy |
| `Readers/IRedactedResults.cs` | The window of module 3: safe files, safe text, form. Never the pii-vault (D.9, 3.12) | Module 3 · Privacy |
| `Messages/ClaimRead.cs`, `Messages/ClaimRedacted.cs` | Queue messages `claim-read` (module 2 → 3) and `claim-redacted` (module 3 → 4) | Module 2, module 3 |
| `Models/DocumentType.cs`, `Fact.cs`, `DocumentFacts.cs`, `FileExtraction.cs`, `ClaimFacts.cs` | What module 4 extracted: per file and per claim (`ClaimFacts` + `FormFacts`). Moved here from module 4 so module 5 can read them (spec 06, T6.2) | Module 4 · Extraction |
| `Readers/IExtractionResults.cs` | The window of module 4: `GetFactsAsync(claimId)` → `ClaimFacts` (D.9) | Module 4 · Extraction |
| `Messages/ClaimExtracted.cs` | Queue message `claim-extracted` (module 4 → 5) | Module 4 |
| `Models/AgentRun.cs`, `AgentResult.cs`, `AgentInput.cs`, `ToolResult.cs` | What the agent did for one claim: recommendation, tool calls with results, guardrail, letter draft. Moved here so module 7 can read it (spec 07) | Module 5 · Agent (ToolResult: module 6) |
| `Readers/IAgentResults.cs` | The window of module 5: one run, or the newest runs (work queue) | Module 5 · Agent |
| `Readers/IPiiVaultReader.cs` | A **separate** window of module 3: token → real value. Only module 7 registers it (7.3) | Module 3 · Privacy |
| `Rules/PayoutRule.cs` | The payout formula. Here because two modules must calculate the same amount: the tool (6) and the review panel (7) (spec 10, decision E) | Module 6 · Tools |
| `Rules/RequiredDocuments.cs` | Table: peril → documents that are needed. Here because the tool (6) checks it and the customer form (7) shows it (spec 09) | Module 6 · Tools |

**Folders = role:** `Models/` published shapes, `Messages/` queue messages, `Readers/` windows (D.9). Namespace follows the folder (`Aegis.Contracts.Models`, ...).

**Rule:** if you change a type here, every module that uses it must still build. That is the point: a shape change is found at build time, not in production (Q.5).
