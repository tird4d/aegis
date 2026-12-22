# Contracts

Shared types that more than one module needs. **No logic, no Azure packages.** Every project may reference it.

| File | What it is | Owner (who decides its shape) |
|---|---|---|
| `Models/Claim.cs` | The claim as module 1 publishes it: `Claim`, `Claimant`, `ClaimFile` | Module 1 · Intake |
| `Models/ClaimStep.cs` | Step document: "module N is done for this claim" (`Completed` / `NeedsAttention`) (D.7) | All modules (same shape) |
| `Models/PerilType.cs` | Water, Theft, Fire | Module 1 · Intake |
| `Models/DocumentRecord.cs`, `Models/ReadOutcome.cs` | One read file as module 2 publishes it (outcome Ok, NoText, LowQuality, Unreadable) | Module 2 · Reading |
| `Messages/ClaimReceived.cs` | Queue message `claim-received`: only IDs, no data (Q.4) | Module 1 · Intake |
| `Json/AegisJson.cs` | The one JSON format for all stored documents (camelCase, enums as text) | All modules |
| `Readers/IClaimReader.cs` | The "window" of module 1: other modules read a claim only through it (D.9) | Module 1 · Intake |
| `Readers/IReadResults.cs` | The window of module 2: files of a claim and their markdown (D.9) | Module 2 · Reading |
| `Models/SafeFileRecord.cs`, `Models/FormContext.cs` | One redacted file and the form without personal data, as module 3 publishes them | Module 3 · Privacy |
| `Readers/IRedactedResults.cs` | The window of module 3: safe files, safe text, form. Never the pii-vault (D.9, 3.12) | Module 3 · Privacy |
| `Messages/ClaimRead.cs`, `Messages/ClaimRedacted.cs` | Queue messages `claim-read` (module 2 → 3) and `claim-redacted` (module 3 → 4) | Module 2, module 3 |

**Folders = role:** `Models/` published shapes, `Messages/` queue messages, `Readers/` windows (D.9). Namespace follows the folder (`Aegis.Contracts.Models`, ...).

**Rule:** if you change a type here, every module that uses it must still build. That is the point: a shape change is found at build time, not in production (Q.5).
