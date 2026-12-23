# Module 5 · Agent

The heart of the system: an LLM agent checks one claim with the tools of module 6 and writes a recommendation (Approve, RequestDocuments, ReferToExpert) with reasons, a summary and a letter draft. A human makes the decision (module 7). Spec: `aegis-docs/specs/06-agent-and-tools.md`.

## Projects

| Project | What it does | References | Used by |
|---|---|---|---|
| `Aegis.Agent` | **Logic**, pure C#: models, prompt, guardrail, context loader, handler, ports `IClaimAgent` + `IAgentRunStore` | Contracts, Aegis.Tools (logic library, no Azure) | Agent.Functions, Agent.Tests |
| `Aegis.Agent.Functions` | **Host** (Azure Functions): queue trigger `claim-extracted`, adapters: `MafClaimAgent` (Microsoft Agent Framework), `CosmosAgentRunStore`, `CosmosPolicySource` | Aegis.Agent, Intake/Reading/Privacy/Extraction `.Client` | Azure (port 7076 locally) |
| `Aegis.Agent.Tests` | xUnit tests with a fake agent (no model, no Azure) | Aegis.Agent | `dotnet test` |
| `Aegis.Agent.Client` | **Window** of module 5 (D.9): `AddAgentResults(...)` registers `IAgentResults` | Contracts, Cosmos | Module 7 · Review |

## Flow (one message)

1. Step already `Completed`? → stop (repeated message, Q.9).
2. `ClaimContextLoader` loads everything once through the windows (D.9): facts (4), safe form → policy number (3), file quality (2), same file in other claims (1), policy (`IPolicySource`).
3. Every tool of `ToolCatalog` is bound to this claim: the model calls it **without parameters** (6.2). Each call is recorded; after 8 calls the tools answer `ToolCallLimitReached`.
4. `MafClaimAgent`: `ChatClientAgent` with the prompt `Prompts/agent.md`, the claim data (`AgentInput`, chosen fields, tokens only, 3.14) and the tools; answer in the strict `AgentResult` schema.
5. **Guardrail** (5.3): all tools are run again in C#; if the model says Approve while a tool says no, the final recommendation becomes ReferToExpert and the violation is stored.
6. `AgentRun` + step into `agent-runs`; the review UI (module 7) reads them.

## Folders (Aegis.Agent)

| Folder | Files |
|---|---|
| `Models/` | empty: the shapes `AgentResult`, `AgentInput`, `AgentRun` live in Contracts, so module 7 can read them |
| `Prompts/` | `agent.md`, embedded, version = name + hash (4.13) |
| `Rules/` | `PromptLibrary`, `Guardrail` + `IGuardrailRule` (new check = one class + one line), `ClaimContextLoader` |
| `Ports/` | `IClaimAgent` (+ `AgentRequest`, `BoundTool`, `AgentOutcome`), `IAgentRunStore` |
| `Handlers/` | `RunAgentHandler` |

## Data it owns

- Cosmos container `agent-runs` (partition key `/claimId`): one `run` and one `step` document per claim. Letter draft with tokens; real names only in module 7 (7.3).
