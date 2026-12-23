using Aegis.Contracts.Models;
using Aegis.Contracts.Readers;
using Aegis.Privacy.Models;
using Aegis.Privacy.Ports;
using Aegis.Privacy.Rules;

namespace Aegis.Privacy.Tests;

// Test "plugs" for the ports of module 3: everything in memory, no Azure.

public class FakeClaimReader : IClaimReader
{
    public Dictionary<Guid, Claim> Claims { get; } = [];

    public Task<Claim?> GetAsync(Guid claimId) => Task.FromResult(Claims.GetValueOrDefault(claimId));

    // Not used by this module's handler.
    public Task<int> CountOtherClaimsWithFileAsync(string sha256, Guid claimId) => Task.FromResult(0);
}

public class FakeReadResults : IReadResults
{
    public List<DocumentRecord> Documents { get; } = [];
    public Dictionary<string, string> Markdown { get; } = [];

    public Task<IReadOnlyList<DocumentRecord>> GetDocumentsAsync(Guid claimId) =>
        Task.FromResult<IReadOnlyList<DocumentRecord>>(Documents.Where(d => d.ClaimId == claimId).ToList());

    public Task<string> ReadMarkdownAsync(string readPath) => Task.FromResult(Markdown[readPath]);
}

// Plays the Language service: finds the given person and company names wherever they appear.
public class FakePiiDetector : IPiiDetector
{
    public List<string> Persons { get; } = [];
    public List<string> Organizations { get; } = [];
    public bool Fail { get; set; }

    public string Name => "fake";

    public Task<PiiDetection> DetectAsync(string text)
    {
        if (Fail)
            throw new HttpRequestException("Language service not available.");

        var persons = Persons.SelectMany(p => Positions(text, p)
            .Select(i => new PiiEntity(PiiType.Person, i, p.Length, p, PiiSource.Language)));
        var organizations = Organizations.SelectMany(o => Positions(text, o)
            .Select(i => new KeepRange(i, i + o.Length)));

        return Task.FromResult(new PiiDetection(persons.ToList(), organizations.ToList()));
    }

    private static IEnumerable<int> Positions(string text, string part)
    {
        for (var i = text.IndexOf(part, StringComparison.Ordinal); i >= 0; i = text.IndexOf(part, i + 1, StringComparison.Ordinal))
            yield return i;
    }
}

public class FakeSafeStore : ISafeStore
{
    public Dictionary<string, string> Files { get; } = [];

    public Task<string> SaveAsync(Guid claimId, string fileId, string safeMarkdown)
    {
        var path = $"claims-safe/{claimId}/{fileId}.md";
        Files[path] = safeMarkdown;
        return Task.FromResult(path);
    }
}

public class FakeContextStore : IContextStore
{
    public Dictionary<string, SafeFileRecord> Files { get; } = [];
    public FormContext? Form { get; private set; }
    public ClaimStep? Step { get; set; }

    public Task<ClaimStep?> GetStepAsync(Guid claimId) => Task.FromResult(Step);

    public Task SaveFileAsync(SafeFileRecord file) { Files[file.Id] = file; return Task.CompletedTask; }
    public Task SaveFormAsync(FormContext form) { Form = form; return Task.CompletedTask; }
    public Task SaveStepAsync(ClaimStep step) { Step = step; return Task.CompletedTask; }
}

public class FakeVaultStore : IVaultStore
{
    public PiiVault? Vault { get; private set; }

    public Task SaveAsync(PiiVault vault) { Vault = vault; return Task.CompletedTask; }
}
