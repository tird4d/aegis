using Aegis.Tools.Models;

namespace Aegis.Tools.Ports;

// Port: where policies come from (spec 06, decision D). The tools do not know the source.
// Today: Cosmos "policies". Later: the conditions PDF (extracted or searched with RAG) or the insurer's system via MCP.
public interface IPolicySource
{
    // null if there is no policy with this number.
    Task<Policy?> GetAsync(string policyNumber);
}
