using Aegis.Contracts.Models;
using Aegis.Review.Models;

namespace Aegis.Review.Ports;

// Port: module 7's own data in the Cosmos container "decisions". Adapter: Cosmos.
public interface IDecisionStore
{
    Task<ReviewDecision?> GetAsync(Guid claimId);
    Task<IReadOnlyList<ReviewDecision>> ListAsync(IReadOnlyList<Guid> claimIds);
    Task SaveAsync(ReviewDecision decision);
    Task SaveStepAsync(ClaimStep step);
}
