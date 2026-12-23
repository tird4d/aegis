using Aegis.Contracts.Models;

namespace Aegis.Agent.Ports;

// Everything the agent gets: fixed instructions, the chosen claim data (3.14), and the tools it may call.
public record AgentRequest(string Instructions, AgentInput Input, IReadOnlyList<BoundTool> Tools);

// A tool already bound to this claim (6.2): the model calls it WITHOUT parameters, so it cannot ask
// about another claim (confused deputy). Run returns the ToolResult as JSON. The handler builds these,
// so recording every call and the call limit are plain C# with tests, not part of the adapter.
public record BoundTool(string Name, string Description, Func<string> Run);

public record AgentOutcome(AgentResult Result, string Model, int InputTokens, int OutputTokens);

// Port: the model with tools in a loop. Adapter: Microsoft Agent Framework (ChatClientAgent). Tests: a fake.
public interface IClaimAgent
{
    Task<AgentOutcome> RunAsync(AgentRequest request);
}
