using Aegis.Review.Models;

namespace Aegis.Review.Rules;

public enum QueueSort { OldestFirst, NewestFirst, HighestAmount }

// Filter, search and sort of the queue, in memory: the page has loaded the rows already.
public static class QueueFilter
{
    // status null = all. The search looks at claim number, customer name and policy number.
    public static IReadOnlyList<QueueItem> Apply(IEnumerable<QueueItem> items, QueueStatus? status, string? search, QueueSort sort)
    {
        var text = search?.Trim() ?? "";
        var found = items
            .Where(i => status is null || i.Status == status)
            .Where(i => $"{i.ClaimId} {i.CustomerName} {i.PolicyNumber}".Contains(text, StringComparison.OrdinalIgnoreCase));

        return (sort switch
        {
            QueueSort.HighestAmount => found.OrderByDescending(i => i.InvoiceTotal ?? 0),
            QueueSort.NewestFirst => found.OrderByDescending(i => i.ReceivedAt),
            _ => found.OrderBy(i => i.ReceivedAt),
        }).ToList();
    }
}
