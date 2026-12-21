using Aegis.Privacy.Models;
using Aegis.Privacy.Rules;

namespace Aegis.Privacy.Ports;

// What the Language service found: personal data to replace, and company names to keep (3.5).
public record PiiDetection(IReadOnlyList<PiiEntity> Entities, IReadOnlyList<KeepRange> Organizations);

// Port: layer 3 of 3.1, names we do not know in advance. Adapter: Azure AI Language PII.
// Positions are in the full text; splitting into chunks is the adapter's job.
public interface IPiiDetector
{
    // e.g. "language-pii 2026-05-01"; stored in SafeFileRecord.Detector.
    string Name { get; }

    Task<PiiDetection> DetectAsync(string text);
}
