namespace Aegis.Intake.Rules;

public record IncomingFile(string FileName, long SizeBytes, byte[] Header);

public static class FileValidator
{
    public const int MaxFiles = 10;
    public const long MaxFileBytes = 10 * 1024 * 1024;   // 10 MB
    public const long MaxTotalBytes = 50 * 1024 * 1024;  // 50 MB
    public const int HeaderLength = 8;                   // how many first bytes the caller must give us

    // Allowed extensions: the first bytes ("magic bytes") their content must start with,
    // and the content type we store. We never trust the content type the client sends (1.15).
    private record FileType(byte[] Signature, string ContentType);

    private static readonly Dictionary<string, FileType> Types = new()
    {
        [".pdf"]  = new([0x25, 0x50, 0x44, 0x46], "application/pdf"),   // %PDF
        [".png"]  = new([0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A], "image/png"),
        [".jpg"]  = new([0xFF, 0xD8, 0xFF], "image/jpeg"),
        [".jpeg"] = new([0xFF, 0xD8, 0xFF], "image/jpeg"),
    };

    // The extension in lower case, e.g. "rechnung.PDF" → ".pdf".
    public static string ExtensionOf(string fileName) => Path.GetExtension(fileName).ToLowerInvariant();

    // Only for files that passed Validate, so the extension is always in the table.
    public static string ContentTypeOf(string fileName) => Types[ExtensionOf(fileName)].ContentType;

    public static IReadOnlyList<string> Validate(IReadOnlyList<IncomingFile> files)
    {
        var errors = new List<string>();

        if (files.Count == 0)
            errors.Add("At least one file is required.");

        if (files.Count > MaxFiles)
            errors.Add($"Too many files: {files.Count} (max {MaxFiles}).");

        foreach (var file in files)
        {
            var extension = ExtensionOf(file.FileName);

            if (!Types.TryGetValue(extension, out var type))
                errors.Add($"{file.FileName}: file type '{extension}' is not allowed.");
            else if (!file.Header.Take(type.Signature.Length).SequenceEqual(type.Signature))
                errors.Add($"{file.FileName}: content is not a real '{extension}' file.");

            if (file.SizeBytes > MaxFileBytes)
                errors.Add($"{file.FileName}: file is larger than 10 MB.");
        }

        if (files.Sum(f => f.SizeBytes) > MaxTotalBytes)
            errors.Add("Total size is larger than 50 MB.");

        return errors;
    }
}