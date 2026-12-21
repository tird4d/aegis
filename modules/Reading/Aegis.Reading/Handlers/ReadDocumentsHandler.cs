using Aegis.Contracts.Messages;
using Aegis.Contracts.Models;
using Aegis.Contracts.Readers;
using Aegis.Reading.Models;
using Aegis.Reading.Ports;
using Aegis.Reading.Rules;

namespace Aegis.Reading.Handlers;

// Module 2: reads every file of a claim and stores the text (2.6).
public class ReadDocumentsHandler(
    IClaimReader claims,          // window of module 1 (D.9)
    ILayoutAnalyzer analyzer,     // Content Understanding
    IReadStore files,             // Blob
    IDocumentStore documents)     // Cosmos "documents"
{
    // At most 3 files at the same time, only to stay under the rate limit (2.8).
    public const int MaxParallelFiles = 3;

    public async Task HandleAsync(ClaimReceived message)
    {
        var claimId = message.ClaimId;

        // 1. Already done? Then this is a repeated message: do nothing (Q.9).
        if (await documents.GetStepAsync(claimId) is { Status: StepStatus.Completed })
            return;

        // 2. The claim and its file list, through the window of module 1.
        //    Not found is not expected (module 1 wrote it before the message was sent):
        //    the exception lets the queue retry, and after 5 tries the message goes to the poison queue.
        var claim = await claims.GetAsync(claimId)
            ?? throw new InvalidOperationException($"Claim {claimId} not found.");

        // 3. Files already read in an earlier try are skipped (2.7).
        var alreadyRead = (await documents.GetDocumentsAsync(claimId)).Select(d => d.Id).ToHashSet();
        var toRead = claim.Files.Where(f => !alreadyRead.Contains(f.FileId)).ToList();

        // 4. Read the files, max 3 at the same time. Each file is saved as soon as it is done,
        //    so a crash in the middle loses no finished work.
        var options = new ParallelOptions { MaxDegreeOfParallelism = MaxParallelFiles };
        await Parallel.ForEachAsync(toRead, options, async (file, _) =>
        {
            var document = await ReadFileAsync(claimId, file);
            await documents.SaveDocumentAsync(document);
        });

        // 5. Step of module 2: Completed if at least one file could be read, else NeedsAttention (2.4).
        var all = await documents.GetDocumentsAsync(claimId);
        var anyReadable = all.Any(d => d.Outcome != ReadOutcome.Unreadable);
        var now = DateTimeOffset.UtcNow;

        var step = anyReadable
            ? new ClaimStep("step", claimId, message.CorrelationId, StepStatus.Completed, Reason: null, Attempts: 1, FinishedAt: now)
            : new ClaimStep("step", claimId, message.CorrelationId, StepStatus.NeedsAttention, "No file could be read.", Attempts: 1, FinishedAt: now);

        await documents.SaveStepAsync(step);
    }

    // Reads one file. A permanent error only marks this file Unreadable (2.4);
    // any other exception goes up, and the queue retries the whole message.
    private async Task<DocumentRecord> ReadFileAsync(Guid claimId, ClaimFile file)
    {
        var readAt = DateTimeOffset.UtcNow;
        try
        {
            await using var content = await files.OpenOriginalAsync(file.BlobPath);
            var layout = await analyzer.AnalyzeAsync(content, file.ContentType);
            var readPath = await files.SaveMarkdownAsync(claimId, file.FileId, layout.Markdown);

            return new DocumentRecord(file.FileId, claimId, file.FileName, file.BlobPath, readPath,
                layout.Pages, TextQuality.Classify(layout.Markdown), Reason: null, readAt);
        }
        catch (UnreadableFileException e)
        {
            return new DocumentRecord(file.FileId, claimId, file.FileName, file.BlobPath, ReadPath: null,
                Pages: 0, ReadOutcome.Unreadable, e.Message, readAt);
        }
    }
}
