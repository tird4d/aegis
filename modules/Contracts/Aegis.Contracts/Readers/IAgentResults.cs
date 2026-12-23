using Aegis.Contracts.Models;

namespace Aegis.Contracts.Readers;

// The "window" of module 5 (D.9): the review UI (module 7) reads the agent's work only through this.
// Module 5 implements it in Aegis.Agent.Client.
public interface IAgentResults
{
    // The run of one claim, or null if the agent has not finished it.
    Task<AgentRun?> GetRunAsync(Guid claimId);

    // The newest runs over all claims, newest first: the work queue of the claims handlers.
    Task<IReadOnlyList<AgentRun>> ListRunsAsync(int max);
}
