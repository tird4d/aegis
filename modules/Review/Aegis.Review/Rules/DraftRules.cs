using Aegis.Review.Models;

namespace Aegis.Review.Rules;

public enum DraftStep { Contract, Incident, Documents, Send }

// Early help for the customer, in German. Module 1 checks the files again and has the last word (1.9, I.10):
// a form can be bypassed, the API cannot.
public static class DraftRules
{
    public const int MaxFiles = 10;
    public const int MaxFileBytes = 10 * 1024 * 1024;
    public const int MaxTotalBytes = 50 * 1024 * 1024;
    public static readonly string[] Extensions = [".pdf", ".jpg", ".jpeg", ".png"];

    // What is still missing in this step. Empty = the customer may go on.
    public static IReadOnlyList<string> Missing(ClaimDraft draft, DraftStep step, DateOnly today)
    {
        var missing = new List<string>();
        switch (step)
        {
            case DraftStep.Contract:
                if (draft.Contract is null) missing.Add("Bitte wählen Sie einen Vertrag.");
                break;
            case DraftStep.Incident:
                if (draft.Peril is null) missing.Add("Bitte wählen Sie, was passiert ist.");
                if (draft.IncidentDate is null) missing.Add("Bitte geben Sie das Schadendatum ein.");
                if (draft.IncidentDate > today) missing.Add("Das Schadendatum liegt in der Zukunft.");
                if (string.IsNullOrWhiteSpace(draft.Description)) missing.Add("Bitte beschreiben Sie kurz den Schaden.");
                break;
            case DraftStep.Documents:
                if (draft.Files.Count == 0) missing.Add("Bitte fügen Sie mindestens eine Datei hinzu.");
                break;
        }
        return missing;
    }

    // Why this file cannot be added, or null. Checked before the content is read.
    public static string? Reject(ClaimDraft draft, string name, long size)
    {
        if (!Extensions.Contains(Path.GetExtension(name).ToLowerInvariant()))
            return $"{name}: Bitte nur PDF, JPG oder PNG.";
        if (size == 0)
            return $"{name}: Die Datei ist leer.";
        if (size > MaxFileBytes)
            return $"{name}: Die Datei ist größer als 10 MB.";
        if (draft.Files.Count >= MaxFiles)
            return $"{name}: Es sind höchstens {MaxFiles} Dateien möglich.";
        if (draft.Files.Sum(f => (long)f.Content.Length) + size > MaxTotalBytes)
            return $"{name}: Alle Dateien zusammen dürfen höchstens 50 MB groß sein.";
        return null;
    }

    // False if the same content is already in the list (module 1 would store it only once, 1.11).
    public static bool Add(ClaimDraft draft, ChosenFile file)
    {
        if (draft.Files.Any(f => f.Content.AsSpan().SequenceEqual(file.Content)))
            return false;
        draft.Files.Add(file);
        return true;
    }
}
