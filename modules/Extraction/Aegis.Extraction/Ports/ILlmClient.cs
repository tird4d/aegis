namespace Aegis.Extraction.Ports;

// The only thing an LLM ever gets from module 4 (3.14): fixed instructions + the safe text of one file.
// Never a whole stored document, never raw text.
public record LlmRequest(string Instructions, string Input);

// The parsed answer plus what we store for traceability and cost.
public record LlmResult<T>(T Output, string Model, int InputTokens, int OutputTokens);

// Port: "ask the model, get an object of type T back". The adapter builds a strict JSON schema
// from T (4.10). Adapter: IChatClient (Microsoft.Extensions.AI) + Azure OpenAI. Tests: a fake.
public interface ILlmClient
{
    Task<LlmResult<T>> CompleteAsync<T>(LlmRequest request);
}
