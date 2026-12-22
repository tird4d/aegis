# Dispatcher

Connects the modules (Q.6). It reads the Cosmos **Change Feed** of every module container. When a module writes its step `Completed`, the Dispatcher puts a message into the queue of the next module. No module ever writes to a queue itself, so "saved, but the message got lost" cannot happen (outbox pattern). Spec: `aegis-docs/specs/03-dispatcher.md`.

## Projects

| Project | What it does | References | Used by |
|---|---|---|---|
| `Aegis.Dispatcher` | **Logic**: `DispatchHandler` (step `Completed` → one message), `StepChange`, port `IQueueSender` | Contracts only | Dispatcher.Functions, Dispatcher.Tests |
| `Aegis.Dispatcher.Functions` | **Host**: one `CosmosDBTrigger` per module container (the route table), queue adapter | Aegis.Dispatcher + Azure SDKs | nobody (it runs) |
| `Aegis.Dispatcher.Tests` | tests of the rule with a fake queue | Aegis.Dispatcher | `dotnet test` |

## Route table (`Triggers/DispatchFunctions.cs`)

| Function | Watches container | Sends to queue | Message |
|---|---|---|---|
| `FromIntake` | `claims` (module 1) | `claim-received` | `ClaimReceived` |
| `FromReading` | `documents` (module 2) | `claim-read` | `ClaimRead` |
| `FromPrivacy` | `contexts` (module 3) | `claim-redacted` | `ClaimRedacted` |
| `FromExtraction` | `extractions` (module 4) | `claim-extracted` | `ClaimExtracted` |

Adding a module = adding one function here.

## Good to know

- It reads changes as its own record `StepChange`, **not** as `ClaimStep`: in `ClaimStep`, `Type` is computed and always says `"step"`.
- Bookmarks ("how far have I read") are in the Cosmos container `leases`, one prefix per function.
- At-least-once: a message can be sent twice; the next module ignores it because it checks its own step first (Q.9).
- Data it owns: only the bookmarks in `leases`. It writes only to queues.
