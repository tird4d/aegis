using System.Security.Cryptography;
using System.Text;
using Aegis.Extraction.Ports;

namespace Aegis.Extraction.Rules;

// One prompt file with its version, e.g. Name "invoice", Version "invoice@1a2b3c4d".
public record Prompt(string Name, string Text, string Version);

// Prompts are files in the repo, compiled into the DLL as embedded resources (4.13).
// The version is the file name + the first 8 hex characters of the SHA-256 of its text:
// change one word → new version, and every stored result says which prompt made it.
public static class PromptLibrary
{
    public static Prompt Get(string name)
    {
        // Resource name = default namespace + folder + file name.
        var resource = $"Aegis.Extraction.Prompts.{name}.md";
        using var stream = typeof(PromptLibrary).Assembly.GetManifestResourceStream(resource)
            ?? throw new InvalidOperationException($"Prompt '{name}' not found.");
        var text = new StreamReader(stream).ReadToEnd();

        var hash = Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(text)));
        return new Prompt(name, text, $"{name}@{hash[..8]}");
    }

    // The request for one file: fixed instructions, then the safe text between delimiters (4.15).
    // This is the only place where LLM input is built (3.14).
    public static LlmRequest BuildRequest(Prompt prompt, string safeText) =>
        new(prompt.Text, $"<document>\n{safeText}\n</document>");
}
