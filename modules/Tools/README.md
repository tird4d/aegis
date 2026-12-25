# Module 6 · Tools

Deterministic insurance rules in C# that the agent (module 5) calls (6.1): the LLM never calculates money and never guesses a rule. No host of its own: the tools run inside the agent's process; the model only asks for a call (spec 06, decision A). Spec: `aegis-docs/specs/06-agent-and-tools.md`.

## Projects

| Project | What it does | References | Used by |
|---|---|---|---|
| `Aegis.Tools` | **Logic**, pure C#: five tools, risk rules, required-documents table, `IPolicySource` port | Contracts only | Agent (module 5), Aegis.Seed, Tools.Tests |
| `Aegis.Tools.Tests` | xUnit tests, every tool and rule with the Cologne case | Aegis.Tools | `dotnet test` |

## Folders

| Folder | Files |
|---|---|
| `Models/` | `Policy` + `PolicyClause` (structured data + conditions text), `ClaimContext` (everything a tool may see for one claim, no PII), `ToolResult` (verdict + reason codes + inputs, 6.6) |
| `Tools/` | `IClaimTool` + `GetPolicy`, `CheckCoverage`, `CalculatePayout`, `ListMissingDocuments`, `CheckRiskSignals` |
| `Rules/` | `RequiredDocuments` (table: peril → documents), `IRiskRule` + five rules in `RiskRules.cs` |
| `Ports/` | `IPolicySource`: today Cosmos; later the conditions PDF (RAG) or the insurer's system via MCP |
| `ToolCatalog.cs` | the one list of tools and risk rules: a new tool or rule = one class + one line here |

## Data it owns

- Cosmos container `policies` (partition key `/policyNumber`): fictional policies, written by `tools/Aegis.Seed` from `testdata/policies.json`
