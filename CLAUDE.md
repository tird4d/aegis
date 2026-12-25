# Aegis (Claims Copilot)

A working prototype in C# on Azure for AI-assisted insurance claims processing: a claim comes in, documents are read, personal data is replaced by tokens before any LLM sees it, an agent checks the claim with deterministic tools, and a human makes the final decision. Built for an on-site interview at adesso in Dortmund on 29.12.2026.

## Docs (source of truth)

The docs live outside this repo, in `/mnt/d/Project/aegis-docs/` (Windows: `D:\Project\aegis-docs`). The plan docs are in Persian; specs are in English.

@/mnt/d/Project/aegis-docs/README.md
@/mnt/d/Project/aegis-docs/build-plan.md
@/mnt/d/Project/aegis-docs/issues.md

Not imported, because they are large; read the relevant section when working on a module:

- `/mnt/d/Project/aegis-docs/decisions.md`: every architecture decision, module by module (e.g. section "ماژول ۱ · Intake").
- `/mnt/d/Project/aegis-docs/glossary.md`: patterns, Cosmos DB terms, limits.
- `/mnt/d/Project/aegis-docs/specs/`: one spec per stage or module, with a task table. The highest-numbered spec is the current one.

## Repo layout

```
Aegis.slnx               # solution: lists all projects
Directory.Build.props    # shared settings: net10.0, nullable, implicit usings, warnings as errors
modules/
  Contracts/Aegis.Contracts/       # queue messages, step documents, shared records
  {Module}/Aegis.{Module}/         # logic library: pure C#, behind interfaces, no Azure packages
  {Module}/Aegis.{Module}.Functions/  # thin host (Azure Functions, isolated worker)
  {Module}/Aegis.{Module}.Tests/   # xUnit tests for the logic library
testdata/eval/           # evaluation: cases, saved runs, RESULTS.md (generated)
tools/                   # Aegis.Seed (policies), Aegis.Eval (evaluation, see modules/Evaluation/README.md)
playground/              # C# learning exercises; git-ignored, not in the solution
```

## Rules

- **Dependency rule:** a logic library references only `Aegis.Contracts`. Azure SDKs belong in the host project only (ports and adapters, decision 10).
- **Just in time:** create a module's projects only when we start that module.
- **Module README:** every module folder (`modules/{Module}/README.md`) explains its projects (what each does, references, who uses it) and the data it owns. Update it when a project is added.
- **Keep it simple (decision 11):** Tirdad must be able to explain every line. Edge cases are documented in decisions.md ("محدودیت‌های آگاهانه"), not implemented.
- **Privacy:** no LLM call ever gets raw text or PII, only tokenized text (P.2). Prompts are built only from a dedicated record with chosen fields, never by serializing a whole document (3.14).
- **Data ownership:** each module writes only to its own Cosmos container (D.2); only the Dispatcher writes to queues (Q.6).
- **New decisions** get a row in decisions.md; open problems go to issues.md and are discussed when their module is built.

## Working style

- Before creating any project or module, explain to Tirdad: (1) its goal, (2) its structure and details (files, dependencies, who uses it), (3) why we do it this way. Only then give the commands.
- Work from the current spec, one task at a time. Say which task we are on; mark it Done in the spec when finished.
- Tirdad is learning C# (he knows Go, Python, PHP/Laravel). For learning tasks he types the code himself: give one small step, explain it (compare with Go, Python or Laravel), wait for his result.
- Persian docs are wrapped in `<div dir="rtl">`; every Persian paragraph, bullet and table cell starts with a Persian word. Specs are written in simple English.

## Commands

```bash
dotnet build         # build the whole solution (run in repo root)
dotnet test          # run all tests

# run the pipeline locally against the real Azure dev resources (needs `az login`), one terminal each
azurite --silent --location ~/.azurite                                           # storage emulator for the Functions hosts
cd modules/Intake/Aegis.Intake.Functions && func start --port 7071              # http://localhost:7071/api/claims
cd modules/Dispatcher/Aegis.Dispatcher.Functions && func start --port 7072
cd modules/Reading/Aegis.Reading.Functions && func start --port 7073
cd modules/Privacy/Aegis.Privacy.Functions && func start --port 7074
cd modules/Extraction/Aegis.Extraction.Functions && func start --port 7075
cd modules/Agent/Aegis.Agent.Functions && func start --port 7076
cd modules/Review/Aegis.Review.Web && dotnet run                              # http://localhost:5080 (form + review UI + /evaluation)
```

Manual end-to-end tests: the Bruno collection in `bruno/` (open it in Bruno, environment `local`), or `bru run intake --env local` with the Bruno CLI.

The .NET SDK is installed in `~/.dotnet` (on PATH via `~/.zshrc`).
