using System.Text.RegularExpressions;
using Aegis.Contracts.Messages;
using Aegis.Contracts.Models;
using Aegis.Contracts.Readers;
using Aegis.Privacy.Models;
using Aegis.Privacy.Ports;
using Aegis.Privacy.Rules;

namespace Aegis.Privacy.Handlers;

// Module 3: replaces the personal data in every file and in the form with tokens (3.10).
public class RedactClaimHandler(
    IClaimReader claims,          // window of module 1 (D.9)
    IReadResults readResults,     // window of module 2 (D.9)
    IPiiDetector detector,        // Azure AI Language PII
    ISafeStore safeFiles,         // Blob "claims-safe"
    IContextStore contexts,       // Cosmos "contexts"
    IVaultStore vault)            // Cosmos "pii-vault"
{
    private static readonly Regex TokenPattern = new(@"\[[A-Z]+_\d+\]");

    public async Task HandleAsync(ClaimRead message)
    {
        var claimId = message.ClaimId;

        // 1. Already done? Then this is a repeated message: do nothing (Q.9).
        if (await contexts.GetStepAsync(claimId) is { Status: StepStatus.Completed })
            return;

        // 2. The claim (for the known values and the form) and the files module 2 could read.
        var claim = await claims.GetAsync(claimId)
            ?? throw new InvalidOperationException($"Claim {claimId} not found.");
        var files = (await readResults.GetDocumentsAsync(claimId))
            .Where(d => d.Outcome is ReadOutcome.Ok or ReadOutcome.LowQuality && d.ReadPath is not null)
            .OrderBy(d => d.Id)   // fixed order → a retry gives the same token numbers
            .ToList();

        // 3. Redact everything in memory first. One Tokenizer for the whole claim (3.7).
        //    If anything fails (service error, leak), we stop here and nothing is stored (fail closed, 3.9).
        var known = KnownEntities.FromClaim(claim);
        var tokenizer = new Tokenizer();

        var safeTexts = new List<(DocumentRecord File, string SafeText)>();
        foreach (var file in files)
        {
            var markdown = await readResults.ReadMarkdownAsync(file.ReadPath!);
            safeTexts.Add((file, await RedactAsync(markdown, known, tokenizer)));
        }
        var description = claim.Description is null ? null : await RedactAsync(claim.Description, known, tokenizer);

        // 4. Only now store. The vault before the texts that use its tokens; the step last.
        var now = DateTimeOffset.UtcNow;
        await vault.SaveAsync(new PiiVault(claimId, tokenizer.Entries, now));

        foreach (var (file, safeText) in safeTexts)
        {
            var safePath = await safeFiles.SaveAsync(claimId, file.Id, safeText);
            var tokens = TokenPattern.Matches(safeText).Select(m => m.Value).Distinct().ToList();
            await contexts.SaveFileAsync(new SafeFileRecord(file.Id, claimId, file.FileName, safePath, tokens,
                Detector: $"known + regex + {detector.Name}", now));
        }

        var c = claim.Claimant;
        await contexts.SaveFormAsync(new FormContext(claimId, claim.PolicyNumber, claim.Peril, claim.IncidentDate,
            description, c.PostalCode, c.City));

        await contexts.SaveStepAsync(new ClaimStep("step", claimId, message.CorrelationId, StepStatus.Completed,
            Reason: null, Attempts: 1, FinishedAt: now));
    }

    // The three layers (3.1) → merge (3.5) → tokens (3.7) → leak check (3.9).
    private async Task<string> RedactAsync(string text, IReadOnlyList<KnownValue> known, Tokenizer tokenizer)
    {
        var language = await detector.DetectAsync(text);

        var entities = KnownEntities.Find(text, known)
            .Concat(RegexDetector.Find(text))
            .Concat(language.Entities);
        var keep = RegexDetector.FindOrganizations(text).Concat(language.Organizations);

        var safe = tokenizer.Replace(text, EntityMerger.Merge(entities, keep));
        LeakGuard.Check(safe, known);
        return safe;
    }
}
