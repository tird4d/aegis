using Aegis.Privacy.Models;
using Aegis.Privacy.Ports;
using Aegis.Privacy.Rules;
using Azure.AI.TextAnalytics;
// The SDK has its own class PiiEntity; this alias says that "PiiEntity" here means ours.
using PiiEntity = Aegis.Privacy.Models.PiiEntity;

namespace Aegis.Privacy.Functions.Adapters;

// Adapter: IPiiDetector with Azure AI Language PII (layer 3 of 3.1), on the Foundry resource.
// The service only finds; replacing happens in our code (3.3).
public class LanguagePiiDetector(TextAnalyticsClient client) : IPiiDetector
{
    // Pinned, so results do not change without us noticing (spec 04, T4.1).
    private const string ModelVersion = "2026-05-01";

    // Below this score a finding of the service is ignored (known values and regex need no score).
    private const double MinScore = 0.6;

    // Service category → our type. Categories not in this list (e.g. DateTime) are ignored: dates stay (3.8).
    private static readonly Dictionary<PiiEntityCategory, PiiType> Types = new()
    {
        [PiiEntityCategory.Person] = PiiType.Person,
        [PiiEntityCategory.Address] = PiiType.Address,
        [PiiEntityCategory.PhoneNumber] = PiiType.Phone,
        [PiiEntityCategory.Email] = PiiType.Email,
        [PiiEntityCategory.InternationalBankingAccountNumber] = PiiType.Iban,
    };

    public string Name => $"language-pii {ModelVersion}";

    public async Task<PiiDetection> DetectAsync(string text)
    {
        var entities = new List<PiiEntity>();
        var organizations = new List<KeepRange>();
        var options = new RecognizePiiEntitiesOptions { ModelVersion = ModelVersion, DisableServiceLogs = true };

        // The service takes at most 5,120 characters per call (3.4).
        foreach (var chunk in Chunker.Split(text))
        {
            var result = await client.RecognizePiiEntitiesAsync(chunk.Text, "de", options);
            foreach (var e in result.Value)
            {
                // Positions are inside the chunk: + chunk.Offset = position in the full text.
                var start = chunk.Offset + e.Offset;

                if (e.Category == PiiEntityCategory.Organization)
                {
                    organizations.Add(new KeepRange(start, start + e.Length));   // keep signal (3.5)
                }
                else if (Types.TryGetValue(e.Category, out var type) && e.ConfidenceScore >= MinScore)
                {
                    entities.Add(new PiiEntity(type, start, e.Length, e.Text, PiiSource.Language));
                }
            }
        }
        return new PiiDetection(entities, organizations);
    }
}
