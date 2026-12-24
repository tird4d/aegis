using Aegis.Contracts.Models;
using Aegis.Intake.Ports;

namespace Aegis.Intake.Tests;

// Test "plugs" for the two ports: they keep everything in memory, no Azure.

public class FakeFileStore : IFileStore
{
    public List<string> SavedPaths { get; } = [];

    public async Task<string> SaveAsync(Guid claimId, string blobName, Stream content, string contentType)
    {
        await content.CopyToAsync(Stream.Null); // read the stream, like a real upload would
        var path = $"claims/{claimId}/{blobName}";
        SavedPaths.Add(path);
        return path;
    }
}

public class FakeClaimStore : IClaimStore
{
    public Dictionary<Guid, (Claim Claim, ClaimStep Step)> Saved { get; } = [];

    // Simulates a race: the next GetAsync sees nothing, as if the other request had not committed yet.
    public bool MissNextGet { get; set; }

    public Task<Claim?> GetAsync(Guid claimId)
    {
        if (MissNextGet)
        {
            MissNextGet = false;
            return Task.FromResult<Claim?>(null);
        }
        return Task.FromResult<Claim?>(Saved.TryGetValue(claimId, out var entry) ? entry.Claim : null);
    }

    public Task<bool> CreateAsync(Claim claim, ClaimStep step) =>
        Task.FromResult(Saved.TryAdd(claim.ClaimId, (claim, step)));
}
