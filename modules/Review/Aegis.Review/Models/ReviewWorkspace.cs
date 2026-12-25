using Aegis.Contracts.Rules;

namespace Aegis.Review.Models;

// What the human does on the detail page before saving: which file is open, which invoices count,
// which decision is chosen. All panels of the page share this one object. Nothing here is stored;
// only "Endgültig entscheiden" writes, through DecideClaimHandler.
public class ReviewWorkspace
{
    private readonly HashSet<string> leftOut = [];

    public ReviewWorkspace(ClaimReview review)
    {
        Review = review;
        Selected = review.Documents.FirstOrDefault();
        Choice = review.Decision?.Decision;

        // A decided claim shows the invoices that were counted then.
        if (review.Decision?.CountedInvoices is { } counted)
            leftOut = Invoices.Select(i => i.FileId).Except(counted).ToHashSet();
    }

    public ClaimReview Review { get; }
    public ReviewDocument? Selected { get; private set; }
    public HumanDecision? Choice { get; set; }

    public void Select(string fileId) => Selected = Review.Documents.FirstOrDefault(d => d.FileId == fileId) ?? Selected;

    // step = 1 or -1; after the last file comes the first one again.
    public void Move(int step)
    {
        if (Selected is not null)
            Selected = Review.Documents[(Position + step + Review.Documents.Count) % Review.Documents.Count];
    }

    public int Position => Review.Documents.ToList().IndexOf(Selected!);

    public IReadOnlyList<ReviewDocument> Invoices => Review.Documents.Where(d => d.IsInvoice).ToList();
    public IReadOnlyList<ReviewDocument> CountedInvoices => Invoices.Where(i => IsCounted(i.FileId)).ToList();
    public bool IsCounted(string fileId) => !leftOut.Contains(fileId);

    public void SetCounted(string fileId, bool counted)
    {
        if (counted) leftOut.Remove(fileId);
        else leftOut.Add(fileId);
    }

    public decimal InvoiceTotal => CountedInvoices.Sum(i => i.InvoiceTotal);

    // Null if the agent calculated no payout (e.g. unknown policy): then the human types the amount.
    public decimal? Payout => Review.Payout is { } basis
        ? PayoutRule.Calculate(InvoiceTotal, basis.Deductible, basis.SumInsured)
        : null;
}
