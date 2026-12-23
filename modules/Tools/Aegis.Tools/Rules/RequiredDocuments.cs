using Aegis.Contracts.Models;

namespace Aegis.Tools.Rules;

// Which documents each peril needs (6.5). Data, not code: a new peril or document = one more row.
// Each inner array is "one of these"; all groups of a peril are needed.
public static class RequiredDocuments
{
    public static readonly IReadOnlyDictionary<PerilType, DocumentType[][]> ByPeril = new Dictionary<PerilType, DocumentType[][]>
    {
        [PerilType.Water] = [[DocumentType.Invoice, DocumentType.Estimate]],
        [PerilType.Theft] = [[DocumentType.PoliceReport], [DocumentType.Receipt]],
        [PerilType.Fire] = [[DocumentType.Invoice, DocumentType.Estimate], [DocumentType.Photo]],
    };
}
