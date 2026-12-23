using Aegis.Contracts.Models;
using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
using Aegis.Agent.Ports;
using Aegis.Agent.Rules;
using Aegis.Contracts.Json;
using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;
using OpenAI.Chat;
using ChatResponseFormat = OpenAI.Chat.ChatResponseFormat;

namespace Aegis.Agent.Functions.Adapters;

// Adapter: IClaimAgent with Microsoft Agent Framework (spec 06, decision E).
// ChatClientAgent = model + instructions + tools + the loop "model asks for a tool → we run it in this
// process → result back to the model → … → final answer". The model never runs code itself (6.1).
public class MafClaimAgent(IChatClient chat) : IClaimAgent
{
    private static readonly JsonSerializerOptions Json = new(AegisJson.Options) { TypeInfoResolver = new DefaultJsonTypeInfoResolver() };

    private static readonly AIJsonSchemaCreateOptions StrictSchema = new()
    {
        TransformOptions = new AIJsonSchemaTransformOptions { DisallowAdditionalProperties = true, RequireAllProperties = true },
    };

    public async Task<AgentOutcome> RunAsync(AgentRequest request)
    {
        // Every tool becomes a function WITHOUT parameters: the claim is already bound in C# (6.2).
        var tools = request.Tools
            .Select(t => (AITool)AIFunctionFactory.Create(t.Run, t.Name, t.Description))
            .ToList();

        var agent = new ChatClientAgent(chat, request.Instructions, "claims-agent", tools: tools);

        // The final answer must follow the AgentResult schema (strict, like module 4, T5.6).
        var schema = AIJsonUtilities.CreateJsonSchema(typeof(AgentResult), serializerOptions: Json, inferenceOptions: StrictSchema);
        var options = new ChatOptions
        {
            // No Temperature: with reasoning "low" this model only accepts the default (T6.5, 400 error with 0).
#pragma warning disable OPENAI001 // reasoning effort is still marked experimental in the SDK
            RawRepresentationFactory = _ => new ChatCompletionOptions
            {
                // "low": a little reasoning helps to pick the tools in a sensible order (decision E).
                ReasoningEffortLevel = ChatReasoningEffortLevel.Low,
                ResponseFormat = ChatResponseFormat.CreateJsonSchemaFormat(
                    nameof(AgentResult), BinaryData.FromString(schema.GetRawText()), jsonSchemaIsStrict: true),
            },
#pragma warning restore OPENAI001
        };

        var response = await agent.RunAsync(PromptLibrary.BuildInput(request.Input),
            options: new ChatClientAgentRunOptions(options));

        var result = JsonSerializer.Deserialize<AgentResult>(response.Text, Json)
            ?? throw new InvalidOperationException("The model returned no AgentResult.");

        var model = (response.RawRepresentation as ChatResponse)?.ModelId ?? "unknown";
        return new AgentOutcome(result, model,
            (int)(response.Usage?.InputTokenCount ?? 0), (int)(response.Usage?.OutputTokenCount ?? 0));
    }
}
