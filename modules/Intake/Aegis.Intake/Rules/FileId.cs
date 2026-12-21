using System.Security.Cryptography;

namespace Aegis.Intake.Rules;

public static class FileId
{
    // Reads the whole stream once and returns the short id and the full hash.
    public static async Task<(string FileId, string Sha256)> ComputeAsync(Stream content)
    {
        var hash = await SHA256.HashDataAsync(content);
        var sha256 = Convert.ToHexStringLower(hash);
        return (sha256[..16], sha256);
    }
}