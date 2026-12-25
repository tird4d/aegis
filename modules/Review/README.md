# Module 7 · Human review

The web app for people: a **customer** reports a claim (`/claim`), a **claims handler** sees the agent's work and makes the final decision (`/review`). The only module that shows real names: the letter preview replaces tokens with values from the vault, in C#, never for an LLM (7.3). Spec: `aegis-docs/specs/07-review.md`.

## Projects

| Project | What it does | References | Used by |
|---|---|---|---|
| `Aegis.Review` | **Logic**, pure C#: decision model, `LetterTemplates` (one letter per decision), `LetterRenderer`, `DocumentList` (every file with its outcome and warnings), `ToolResults` (reads the tool results of a run), `CheckList` and `GermanTexts` (codes → German), `ReviewWorkspace` (what the human does before saving), `ReviewQueries` (read side), `DecideClaimHandler` (write side), port `IDecisionStore` | Contracts only | Review.Web, Review.Tests |
| `Aegis.Review.Web` | **Host**: Blazor Server (ASP.NET Core) with MudBlazor. Pages, panels, adapters `CosmosDecisionStore` and `IntakeApi` (calls the HTTP door of module 1) | Aegis.Review, Aegis.Evaluation (page `/evaluation`: saved test runs, read only), Intake/Reading/Privacy/Extraction/Agent `.Client` | browser, http://localhost:5080; on Azure: Container App `ca-aegis-review` (image from `Dockerfile`, build context = repo root) |
| `Aegis.Review.Tests` | xUnit tests with fakes | Aegis.Review | `dotnet test` |

## Pages

| Route | For | What |
|---|---|---|
| `/claim` | customer | form in 4 steps (contract, incident, documents, send) → `POST /api/claims` of module 1; the form stores nothing itself. Own layout `CustomerLayout`, no links to the review pages. No login yet: the visitor picks one of two test customers (`demo-customers.json`). Logic: `ClaimDraft` (what is filled in), `DraftRules` (what is missing, which files are accepted) |
| `/review` | claims handler | every claim with its status (to decide, stuck, running, decided), filter, search, sort. Rules: `QueueRow` (status, hints), `QueueFilter` |
| `/review/{claimId}` | claims handler | panels: overview, AI recommendation + checks, documents with preview, payout (choose invoices), decision + letter, history |
| `/review/{claimId}/files/{fileId}` | the preview | endpoint in `Program.cs`: streams one original file from the private Blob |

**Extension point:** the detail page renders `ReviewPanels.All` (`Components/Panels/ReviewPanel.cs`). All panels share one `ReviewWorkspace` (open file, counted invoices, chosen decision); a panel that changes it calls `Refresh`. A new section (AI chat about the claim, similar claims, policy text) = one component inheriting `ReviewPanel` + one line in that list.

## Data it owns

- Cosmos container `decisions` (partition key `/claimId`): one `decision` (final decision, note, approved amount, counted invoices, letter with tokens, followed the agent: yes / no / null after ReferToExpert, who, when) and one `step` per claim

It reads through the windows: `IAgentResults` (5), `IExtractionResults` (4), `IReadResults` (2, could the file be read), `IClaimReader` (1, customer name and list of files), `IClaimList` (1, all claims for the queue), `IClaimFileReader` (1, original files, only here), `IPiiVaultReader` (3, only here).
