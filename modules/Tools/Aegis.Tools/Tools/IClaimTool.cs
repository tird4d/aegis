using Aegis.Contracts.Models;
using Aegis.Tools.Models;

namespace Aegis.Tools.Tools;

// One deterministic business rule the agent can call (6.1). Adding a tool = one new class
// implementing this + one registration line; the agent offers every registered tool to the model.
// Three rules (6.2): read-only, only this claim (the context is given, the model passes no ids),
// structured result with reason codes.
public interface IClaimTool
{
    // Name and description go to the model, so it knows when to call the tool.
    string Name { get; }
    string Description { get; }

    ToolResult Run(ClaimContext context);
}
