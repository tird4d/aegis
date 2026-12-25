using Aegis.Contracts.Models;
using Aegis.Review.Models;

namespace Aegis.Review.Rules;

// Turns what the modules know about one claim into a row of the queue. Pure function, no loading.
public static class QueueRow
{
    // The pipeline needs about one minute. After this time without a result, a human should look.
    public static readonly TimeSpan StuckAfter = TimeSpan.FromMinutes(10);

    // The agent is done: open or decided.
    public static QueueItem Checked(Claim claim, AgentRun run, ReviewDecision? decision, DateTimeOffset now) =>
        Row(claim, decision is null ? QueueStatus.Open : QueueStatus.Decided,
            decision is null ? "seit " + Age(now - run.RanAt) : DecisionText(decision)) with
        {
            InvoiceTotal = run.Input.Documents.Where(d => d.Type == DocumentType.Invoice).Sum(d => d.Total ?? 0),
            Recommendation = run.Recommendation,
            Hints = Hints(run),
        };

    // No result yet: running or stuck. read and hasFacts show how far the claim came.
    public static QueueItem Unchecked(Claim claim, IReadOnlyList<DocumentRecord> read, bool hasFacts, DateTimeOffset now)
    {
        // Module 2 stops here (2.4): waiting does not help, the customer must send new files.
        if (read.Count > 0 && read.Count == claim.Files.Count && read.All(d => d.Outcome == ReadOutcome.Unreadable))
            return Row(claim, QueueStatus.Stuck, "Keine Datei ist lesbar");

        var step = read.Count < claim.Files.Count ? "Dateien lesen"
            : !hasFacts ? "Daten schützen und Fakten erfassen"
            : "KI-Prüfung";
        var age = now - claim.ReceivedAt;
        return age > StuckAfter
            ? Row(claim, QueueStatus.Stuck, $"{step}, seit {Age(age)}")
            : Row(claim, QueueStatus.Running, step);
    }

    private static QueueItem Row(Claim claim, QueueStatus status, string detail) =>
        new(claim.ClaimId, claim.Claimant.Name, claim.PolicyNumber, claim.Peril, claim.ReceivedAt, claim.Files.Count,
            InvoiceTotal: null, Recommendation: null, Hints: [], status, detail);

    private static IReadOnlyList<string> Hints(AgentRun run)
    {
        var risks = ToolResults.Find(run, "CheckRiskSignals")?.Reasons ?? [];
        var documents = ToolResults.Find(run, "ListMissingDocuments")?.Reasons ?? [];
        return [.. risks.Select(code => CheckList.RiskText(code).Title), .. documents.Select(GermanTexts.MissingDocument)];
    }

    private static string DecisionText(ReviewDecision decision) =>
        decision.ApprovedAmount is { } amount
            ? $"{GermanTexts.Of(decision.Decision)}: {GermanFormat.Euro(amount)}"
            : GermanTexts.Of(decision.Decision);

    public static string Age(TimeSpan age) => age switch
    {
        { TotalMinutes: < 1 } => "weniger als 1 Minute",
        { TotalMinutes: < 60 } => Count((int)age.TotalMinutes, "Minute", "Minuten"),
        { TotalHours: < 24 } => Count((int)age.TotalHours, "Stunde", "Stunden"),
        _ => Count((int)age.TotalDays, "Tag", "Tagen"),
    };

    private static string Count(int n, string one, string many) => $"{n} {(n == 1 ? one : many)}";
}
