namespace Aegis.Intake;

public record IncomingFile(string FileName, long SizeBytes);

public static class FileValidator
{
    public const int MaxFiles = 10;
    public const long MaxFileBytes = 10 * 1024 * 1024;   // 10 MB
    public const long MaxTotalBytes = 50 * 1024 * 1024;  // 50 MB

    private static readonly string[] AllowedExtensions = [".pdf", ".jpg", ".jpeg", ".png"];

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

            if (!AllowedExtensions.Contains(extension))
                errors.Add($"{file.FileName}: file type '{extension}' is not allowed.");

            if (file.SizeBytes > MaxFileBytes)
                errors.Add($"{file.FileName}: file is larger than 10 MB.");
        }

        if (files.Sum(f => f.SizeBytes) > MaxTotalBytes)
            errors.Add("Total size is larger than 50 MB.");

        return errors;
    }
}