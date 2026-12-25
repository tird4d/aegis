using Aegis.Contracts.Models;
using Aegis.Tools;
using Aegis.Tools.Models;
using Aegis.Tools.Rules;
using Aegis.Tools.Tools;

namespace Aegis.Tools.Tests;

// The Cologne claim as it really came out of modules 1–4, and policy POL-1001 from testdata/policies.json.
internal static class Cologne
{
    public static readonly Guid ClaimId = Guid.NewGuid();

    public static readonly Policy Policy = new("POL-1001", new DateOnly(2026, 1, 1), new DateOnly(2026, 12, 31),
        [PerilType.Water, PerilType.Fire], Deductible: 500, SumInsured: 50000,
        [new PolicyClause("§3", "Leitungswasser", "Versichert sind Schäden durch Wasser …", PerilType.Water)]);

    public static FileExtraction Invoice(DateOnly date, decimal total, decimal advance = 0) =>
        new("f1", ClaimId, "rechnung.pdf", DocumentType.Invoice,
            new InvoiceFacts(new Fact<string>("Bauunternehmung Muster", "Bauunternehmung Muster"),
                new Fact<DateOnly>(date, "10.02.2018"),
                new Fact<decimal>(total, "4.162,92 €"),
                advance > 0 ? new Fact<decimal>(advance, "2.000,00 €") : null),
            null, null, [], "v", "m", 0, 0, DateTimeOffset.UtcNow);

    public static FileExtraction Document(string id, DocumentType type, params string[] unverified) =>
        new(id, ClaimId, $"{id}.pdf", type, null, null, null, unverified, null, null, 0, 0, DateTimeOffset.UtcNow);

    public static ClaimContext Context(
        PerilType peril = PerilType.Water, DateOnly? incident = null, Policy? policy = null, bool noPolicy = false,
        IReadOnlyList<FileExtraction>? documents = null, IReadOnlyList<DocumentRecord>? read = null, int sameFile = 1)
    {
        var docs = documents ?? [Invoice(new DateOnly(2018, 2, 10), 4162.92m, advance: 2000)];
        var invoiceTotal = docs.Where(d => d.DocumentType == DocumentType.Invoice).Sum(d => d.Invoice?.Total?.Value ?? 0);
        var facts = new ClaimFacts(ClaimId,
            new FormFacts(peril, incident ?? new DateOnly(2026, 12, 1), "51000", "Wasserschaden an der Fassade"),
            docs, invoiceTotal, EstimateTotal: 0, DateTimeOffset.UtcNow);
        return new ClaimContext(ClaimId, facts, "POL-1001", noPolicy ? null : policy ?? Policy, read ?? [],
            sameFile > 0 ? new Dictionary<string, int> { ["f1"] = sameFile } : new Dictionary<string, int>());
    }
}

public class GetPolicyTests
{
    [Fact]
    public void Returns_the_policy_data()
    {
        var result = new GetPolicy().Run(Cologne.Context());

        Assert.Equal(GetPolicy.Found, result.Verdict);
        Assert.Equal(500m, result.Inputs["deductible"]);
    }

    [Fact]
    public void Says_when_there_is_no_policy()
    {
        Assert.Equal(GetPolicy.NotFound, new GetPolicy().Run(Cologne.Context(noPolicy: true)).Verdict);
    }
}

public class CheckCoverageTests
{
    [Fact]
    public void Water_damage_inside_the_period_is_covered_and_names_the_clause()
    {
        var result = new CheckCoverage().Run(Cologne.Context());

        Assert.Equal(CheckCoverage.Covered, result.Verdict);
        Assert.Equal(["IncidentDateWithinPolicyPeriod", "PerilCovered"], result.Reasons);
        Assert.StartsWith("§3 Leitungswasser", (string)result.Inputs["clause"]!);
    }

    [Fact]
    public void A_peril_not_in_the_policy_is_not_covered()
    {
        var result = new CheckCoverage().Run(Cologne.Context(peril: PerilType.Theft));

        Assert.Equal(CheckCoverage.NotCovered, result.Verdict);
        Assert.Contains("PerilNotCovered", result.Reasons);
    }

    [Fact]
    public void An_incident_after_the_policy_ended_is_not_covered()
    {
        var result = new CheckCoverage().Run(Cologne.Context(incident: new DateOnly(2027, 1, 5)));

        Assert.Equal(CheckCoverage.NotCovered, result.Verdict);
        Assert.Contains("IncidentDateOutsidePolicyPeriod", result.Reasons);
    }

    [Fact]
    public void Without_policy_coverage_is_unknown()
    {
        Assert.Equal(CheckCoverage.Unknown, new CheckCoverage().Run(Cologne.Context(noPolicy: true)).Verdict);
    }
}

public class CalculatePayoutTests
{
    [Fact]
    public void Invoice_minus_deductible_and_advance_payments_are_reported()
    {
        var result = new CalculatePayout().Run(Cologne.Context());

        Assert.Equal(CalculatePayout.Calculated, result.Verdict);
        Assert.Equal(3662.92m, result.Inputs["payout"]);   // 4,162.92 − 500
        Assert.Contains("AdvancePaymentsNotIncluded", result.Reasons);
    }

    [Fact]
    public void Below_the_deductible_there_is_nothing_to_pay()
    {
        var context = Cologne.Context(documents: [Cologne.Invoice(new DateOnly(2026, 12, 5), 300m)]);

        var result = new CalculatePayout().Run(context);

        Assert.Equal(CalculatePayout.NothingToPay, result.Verdict);
        Assert.Equal(0m, result.Inputs["payout"]);
    }

    [Fact]
    public void The_payout_is_capped_at_the_sum_insured()
    {
        var context = Cologne.Context(documents: [Cologne.Invoice(new DateOnly(2026, 12, 5), 80000m)]);

        var result = new CalculatePayout().Run(context);

        Assert.Equal(50000m, result.Inputs["payout"]);
        Assert.Contains("CappedAtSumInsured", result.Reasons);
    }

    [Fact]
    public void Without_a_verified_invoice_the_payout_is_unknown()
    {
        var context = Cologne.Context(documents: [Cologne.Document("p1", DocumentType.Photo)]);

        Assert.Equal(CalculatePayout.Unknown, new CalculatePayout().Run(context).Verdict);
    }
}

public class ListMissingDocumentsTests
{
    [Fact]
    public void Water_with_an_invoice_is_complete()
    {
        Assert.Equal(ListMissingDocuments.Complete, new ListMissingDocuments().Run(Cologne.Context()).Verdict);
    }

    [Fact]
    public void Theft_needs_a_police_report_and_a_receipt()
    {
        var result = new ListMissingDocuments().Run(Cologne.Context(peril: PerilType.Theft));

        Assert.Equal(["MissingPoliceReport", "MissingReceipt"], result.Reasons);
    }

    [Fact]
    public void Fire_needs_a_photo_too()
    {
        var result = new ListMissingDocuments().Run(Cologne.Context(peril: PerilType.Fire));

        Assert.Equal(["MissingPhoto"], result.Reasons);
    }

    [Fact]
    public void A_blurry_scan_needs_a_better_copy()
    {
        var blurry = new DocumentRecord("f9", Cologne.ClaimId, "scan.pdf", "claims/x/f9.pdf", "claims-read/x/f9.md",
            1, ReadOutcome.LowQuality, null, DateTimeOffset.UtcNow);

        var result = new ListMissingDocuments().Run(Cologne.Context(read: [blurry]));

        Assert.Equal(ListMissingDocuments.Missing, result.Verdict);
        Assert.Contains("BetterCopyNeeded", result.Reasons);
        Assert.Equal(["f9"], (List<string>)result.Inputs["betterCopyNeeded"]!);
    }
}

public class CheckRiskSignalsTests
{
    private static CheckRiskSignals Tool() => new(ToolCatalog.RiskRules());

    [Fact]
    public void The_cologne_claim_has_two_signals()
    {
        var result = Tool().Run(Cologne.Context());

        Assert.Equal(CheckRiskSignals.Signals, result.Verdict);
        Assert.Equal(["InvoiceDateBeforeIncident", "SameFileInOtherClaim"], result.Reasons);
    }

    [Fact]
    public void A_clean_claim_has_no_signals()
    {
        var context = Cologne.Context(documents: [Cologne.Invoice(new DateOnly(2026, 12, 5), 1200m)], sameFile: 0);

        Assert.Equal(CheckRiskSignals.NoSignals, Tool().Run(context).Verdict);
    }

    [Fact]
    public void An_incident_soon_after_the_policy_start_is_a_signal()
    {
        var newPolicy = Cologne.Policy with { ValidFrom = new DateOnly(2026, 11, 20) };
        var context = Cologne.Context(policy: newPolicy,
            documents: [Cologne.Invoice(new DateOnly(2026, 12, 5), 1200m)], sameFile: 0);

        Assert.Equal(["IncidentSoonAfterPolicyStart"], Tool().Run(context).Reasons);
    }

    [Fact]
    public void Unverified_fields_and_unclassified_documents_are_a_signal()
    {
        var context = Cologne.Context(sameFile: 0, documents:
        [
            Cologne.Invoice(new DateOnly(2026, 12, 5), 1200m) with { Unverified = ["total"] },
            Cologne.Document("o1", DocumentType.Other),
        ]);

        Assert.Contains("UnverifiedOrUnclassified", Tool().Run(context).Reasons);
    }

    // I.20: the PDF and a photo of the same invoice have different hashes, so only date and total show it.
    [Fact]
    public void Two_invoices_with_the_same_date_and_total_are_probably_the_same()
    {
        var pdf = Cologne.Invoice(new DateOnly(2026, 12, 18), 1284.50m);
        var photo = pdf with { Id = "f2", FileName = "IMG_2041.jpg" };
        var other = Cologne.Invoice(new DateOnly(2026, 12, 22), 2346m) with { Id = "f3" };

        var signal = new PossibleDuplicateInvoice().Check(Cologne.Context(documents: [pdf, photo, other]))!;

        Assert.Equal(["f1", "f2"], (IEnumerable<string>)signal.Inputs["files"]!);
    }

    [Fact]
    public void Same_total_on_another_day_is_not_a_duplicate()
    {
        var first = Cologne.Invoice(new DateOnly(2026, 12, 18), 100m);
        var second = Cologne.Invoice(new DateOnly(2026, 12, 19), 100m) with { Id = "f2" };

        Assert.Null(new PossibleDuplicateInvoice().Check(Cologne.Context(documents: [first, second])));
    }

    [Fact]
    public void An_estimate_is_not_a_duplicate_of_its_invoice()
    {
        var invoice = Cologne.Invoice(new DateOnly(2026, 12, 18), 100m);
        var estimate = invoice with { Id = "f2", DocumentType = DocumentType.Estimate };

        Assert.Null(new PossibleDuplicateInvoice().Check(Cologne.Context(documents: [invoice, estimate])));
    }

    // Extension point (spec 06): a new risk signal is one new class, nothing else changes.
    private class ManyFilesRule : IRiskRule
    {
        public RiskSignal? Check(ClaimContext context) =>
            context.Facts.Documents.Count > 0 ? new RiskSignal("ManyFiles", new Dictionary<string, object?>()) : null;
    }

    [Fact]
    public void A_new_rule_is_only_one_class()
    {
        var tool = new CheckRiskSignals([.. ToolCatalog.RiskRules(), new ManyFilesRule()]);

        Assert.Contains("ManyFiles", tool.Run(Cologne.Context()).Reasons);
    }
}
