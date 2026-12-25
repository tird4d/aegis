using Aegis.Contracts.Models;
using Aegis.Review.Models;

namespace Aegis.Review.Rules;

// Every file of a claim, in the order the customer sent them (spec 10, decision F).
// It starts from the claim itself (module 1 knows all files), so a broken file cannot disappear (I.21).
public static class DocumentList
{
    public static IReadOnlyList<ReviewDocument> Build(
        IReadOnlyList<ClaimFile> files, IReadOnlyList<DocumentRecord> read, ClaimFacts? facts, AgentRun run)
    {
        var warnings = ToolResults.WarningsByFile(run);
        return files
            .Select(file =>
            {
                var record = read.FirstOrDefault(d => d.Id == file.FileId);
                return new ReviewDocument(file.FileId, file.FileName, file.ContentType, record?.Outcome, record?.ReadAt,
                    facts?.Documents.FirstOrDefault(d => d.Id == file.FileId),
                    warnings[file.FileId].ToList());
            })
            .ToList();
    }
}
