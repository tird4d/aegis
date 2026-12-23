using Aegis.Agent.Models;
using Aegis.Contracts.Models;

namespace Aegis.Agent.Ports;

// Port: module 5's own data in the Cosmos container "agent-runs". Adapter: Cosmos.
public interface IAgentRunStore
{
    Task<ClaimStep?> GetStepAsync(Guid claimId);
    Task SaveRunAsync(AgentRun run);
    Task SaveStepAsync(ClaimStep step);
}
