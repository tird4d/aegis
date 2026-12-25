using Aegis.Contracts.Models;

namespace Aegis.Contracts.Readers;

// A SEPARATE window of module 1: all claims, for the work queue of module 7 (spec 10, stage 4).
// Not part of IClaimReader on purpose: the other modules work on one claim and must not list all customers.
public interface IClaimList
{
    // The newest claims, newest first.
    Task<IReadOnlyList<Claim>> ListAsync(int max);
}
