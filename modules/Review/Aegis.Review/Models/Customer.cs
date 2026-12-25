using Aegis.Contracts.Models;

namespace Aegis.Review.Models;

// A customer of the insurer with the contracts they hold. Today from demo-customers.json;
// in real life from the insurer's policy administration system, after a login (spec 09).
public record Customer(
    string Name,
    string Street,
    string PostalCode,
    string City,
    string Email,
    string Phone,
    IReadOnlyList<Contract> Contracts);

public record Contract(
    string PolicyNumber,
    string Product,
    DateOnly ValidFrom,
    DateOnly ValidTo,
    IReadOnlyList<PerilType> CoveredPerils,
    decimal Deductible)
{
    public bool IsActive(DateOnly today) => ValidFrom <= today && today <= ValidTo;
}
