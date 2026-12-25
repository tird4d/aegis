using Aegis.Contracts.Models;

namespace Aegis.Review.Models;

// A file the customer has chosen. The bytes are read at once: the browser forgets a file
// as soon as the customer chooses the next one.
public record ChosenFile(string Name, byte[] Content);

// What the customer has filled in so far. It lives only on the page; nothing is stored before "send".
public class ClaimDraft(Customer customer)
{
    // One key per draft, not per click: a retry after an error sends the SAME key,
    // so module 1 answers with the same claim (1.13). A new report is a new draft, so a new key.
    public string IdempotencyKey { get; } = Guid.NewGuid().ToString();

    public Customer Customer { get; } = customer;
    public Contract? Contract { get; private set; }
    public PerilType? Peril { get; set; }
    public DateOnly? IncidentDate { get; set; }
    public string Description { get; set; } = "";
    public List<ChosenFile> Files { get; } = [];

    // Another contract covers other perils, so a peril chosen before may not fit any more.
    public void Choose(Contract contract)
    {
        Contract = contract;
        if (Peril is { } peril && !contract.CoveredPerils.Contains(peril))
            Peril = null;
        if (contract.CoveredPerils.Count == 1)
            Peril = contract.CoveredPerils[0];
    }
}
