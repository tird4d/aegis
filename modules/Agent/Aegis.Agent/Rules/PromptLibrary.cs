using Aegis.Contracts.Models;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Aegis.Agent.Ports;
using Aegis.Contracts.Json;

namespace Aegis.Agent.Rules;

public record Prompt(string Name, string Text, string Version);

// Same idea as module 4 (4.13): the prompt is a file compiled into the DLL; version = name + hash.
public static class PromptLibrary
{
    public static Prompt Get(string name)
    {
        var resource = $"Aegis.Agent.Prompts.{name}.md";
        using var stream = typeof(PromptLibrary).Assembly.GetManifestResourceStream(resource)
            ?? throw new InvalidOperationException($"Prompt '{name}' not found.");
        var text = new StreamReader(stream).ReadToEnd();
        var hash = Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(text)));
        return new Prompt(name, text, $"{name}@{hash[..8]}");
    }

    // The user message: the chosen claim data as JSON between delimiters (4.15). The only place it is built (3.14).
    public static string BuildInput(AgentInput input) =>
        $"<claim>\n{JsonSerializer.Serialize(input, AegisJson.Options)}\n</claim>";
}
