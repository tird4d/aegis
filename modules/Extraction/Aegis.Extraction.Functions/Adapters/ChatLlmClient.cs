using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
using Aegis.Contracts.Json;
using Aegis.Extraction.Ports;
using Microsoft.Extensions.AI;
using OpenAI.Chat;
using ChatMessage = Microsoft.Extensions.AI.ChatMessage;
using ChatResponseFormat = OpenAI.Chat.ChatResponseFormat;

namespace Aegis.Extraction.Functions.Adapters;

// Adapter: ILlmClient with IChatClient (Microsoft.Extensions.AI, the standard .NET interface that
// Microsoft Agent Framework in module 5 also uses) on Azure OpenAI (spec 05, decisions B and D).
public class ChatLlmClient(IChatClient chat) : ILlmClient
{
    // Our JSON format (camelCase, enums as text). The schema code needs an explicit type resolver.
    private static readonly JsonSerializerOptions Json = new(AegisJson.Options) { TypeInfoResolver = new DefaultJsonTypeInfoResolver() };

    // Strict mode only accepts schemas where every object lists all its fields and allows no others.
    private static readonly AIJsonSchemaCreateOptions StrictSchema = new()
    {
        TransformOptions = new AIJsonSchemaTransformOptions { DisallowAdditionalProperties = true, RequireAllProperties = true },
    };

    public async Task<LlmResult<T>> CompleteAsync<T>(LlmRequest request)
    {
        // The JSON schema comes from the C# record T, including its [Description] texts (4.10).
        var schema = AIJsonUtilities.CreateJsonSchema(typeof(T), serializerOptions: Json, inferenceOptions: StrictSchema);

        var options = new ChatOptions
        {
            Temperature = 0,
            // Settings IChatClient has no name for: passed to the OpenAI SDK directly (T5.6):
            // "strict: true" forces the model to follow the schema (without it, it only imitated it),
            // reasoning effort "none" = no hidden reasoning tokens, most stable output (T5.1).
#pragma warning disable OPENAI001 // reasoning effort is still marked experimental in the SDK
            RawRepresentationFactory = _ => new ChatCompletionOptions
            {
                ReasoningEffortLevel = new ChatReasoningEffortLevel("none"),
                ResponseFormat = ChatResponseFormat.CreateJsonSchemaFormat(
                    typeof(T).Name, BinaryData.FromString(schema.GetRawText()), jsonSchemaIsStrict: true),
            },
#pragma warning restore OPENAI001
        };

        // Exactly two messages: fixed instructions + the safe text (3.14).
        var response = await chat.GetResponseAsync(
            [new ChatMessage(ChatRole.System, request.Instructions), new ChatMessage(ChatRole.User, request.Input)], options);

        var output = JsonSerializer.Deserialize<T>(response.Text, Json)
            ?? throw new InvalidOperationException($"The model returned no {typeof(T).Name}.");

        return new LlmResult<T>(output, response.ModelId ?? "unknown",
            (int)(response.Usage?.InputTokenCount ?? 0), (int)(response.Usage?.OutputTokenCount ?? 0));
    }
}
