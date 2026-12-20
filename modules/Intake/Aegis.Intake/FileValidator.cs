namespace Aegis.Intake;

public record IncomingFile(string FileName, long SizeBytes, byte[] Header);

public static class FileValidator
{
    public const int MaxFiles = 10;
    public const long MaxFileBytes = 10 * 1024 * 1024;   // 10 MB
    public const long MaxTotalBytes = 50 * 1024 * 1024;  // 50 MB
    public const int HeaderLength = 8;                   // how many first bytes the caller must give us

    // Allowed extensions and the first bytes ("magic bytes") their content must start with.
    private static readonly Dictionary<string, byte[]> Signatures = new()
    {
        [".pdf"]  = [0x25, 0x50, 0x44, 0x46],                          // %PDF
        [".png"]  = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A],
        [".jpg"]  = [0xFF, 0xD8, 0xFF],
        [".jpeg"] = [0xFF, 0xD8, 0xFF],
    };

    public static IReadOnlyList<string> Validate(IReadOnlyList<IncomingFile> files)
    {
        var errors = new List<string>();

        if (files.Count == 0)
            errors.Add("At least one file is required.");

        if (files.Count > MaxFiles)
            errors.Add($"Too many files: {files.Count} (max {MaxFiles}).");

        foreach (var file in files)
        {
            var extension = Path.GetExtension(file.FileName).ToLowerInvariant();

            if (!Signatures.TryGetValue(extension, out var signature))
                errors.Add($"{file.FileName}: file type '{extension}' is not allowed.");
            else if (!file.Header.Take(signature.Length).SequenceEqual(signature))
                errors.Add($"{file.FileName}: content is not a real '{extension}' file.");

            if (file.SizeBytes > MaxFileBytes)
                errors.Add($"{file.FileName}: file is larger than 10 MB.");
        }

        if (files.Sum(f => f.SizeBytes) > MaxTotalBytes)
            errors.Add("Total size is larger than 50 MB.");

        return errors;
    }
}