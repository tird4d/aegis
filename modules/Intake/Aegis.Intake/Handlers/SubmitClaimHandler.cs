using Aegis.Contracts.Models;
using Aegis.Contracts.Tracing;
using Aegis.Intake.Models;
using Aegis.Intake.Ports;
using Aegis.Intake.Rules;

namespace Aegis.Intake.Handlers;

public class SubmitClaimHandler(IFileStore files, IClaimStore claims)
{
    public async Task<SubmitClaimResult> HandleAsync(SubmitClaimRequest request)
    {
        // 1. The idempotency key is required (1.13).
        if (string.IsNullOrWhiteSpace(request.IdempotencyKey))
            return Rejected("Header 'Idempotency-Key' is required.");

        // 2. Validate the files: type, magic bytes, size, count (1.9, I.10).
        var incoming = new List<IncomingFile>();
        foreach (var file in request.Files)
            incoming.Add(new IncomingFile(file.FileName, file.SizeBytes, await ReadHeaderAsync(file)));

        var errors = FileValidator.Validate(incoming);
        if (errors.Count > 0)
            return new SubmitClaimResult(null, null, errors);

        // 3. Same key → same claimId (1.13).
        var claimId = ClaimIds.FromIdempotencyKey(request.IdempotencyKey);

        // 4. Already stored? Then this is a repeated request: same answer, nothing new.
        if (await claims.GetAsync(claimId) is { } existing)
            return Accepted(claimId, existing.CorrelationId);

        // 5. Store each file once (1.11, 1.14: hash first, then upload).
        //    Extension and content type come from the checked file type, not from the client (1.15).
        var stored = new List<ClaimFile>();
        foreach (var file in request.Files)
        {
            var (fileId, sha256) = await HashAsync(file);

            if (stored.Any(f => f.FileId == fileId))
                continue; // the same file twice in one claim is stored once

            var contentType = FileValidator.ContentTypeOf(file.FileName);
            var blobName = fileId + FileValidator.ExtensionOf(file.FileName);

            await using var content = file.OpenRead();
            var path = await files.SaveAsync(claimId, blobName, content, contentType);
            stored.Add(new ClaimFile(fileId, file.FileName, contentType, file.SizeBytes, sha256, path));
        }

        // 6. Commit point: claim and step together (1.10, D.7).
        var now = DateTimeOffset.UtcNow;
        var claim = new Claim(
            Id: claimId,
            ClaimId: claimId,
            CorrelationId: ClaimTrace.NewCorrelationId(), // = the trace id, so data and telemetry share one id
            PolicyNumber: request.PolicyNumber,
            Peril: request.Peril,
            IncidentDate: request.IncidentDate,
            Description: request.Description,
            Claimant: request.Claimant,
            Files: stored,
            ReceivedAt: now);
        var step = new ClaimStep("step", claimId, claim.CorrelationId, StepStatus.Completed, Reason: null, Attempts: 1, FinishedAt: now);

        if (!await claims.CreateAsync(claim, step))
        {
            // 7a. A parallel request with the same key was faster (Conflict). Our claim was not saved,
            //     so we answer with the stored one: same claimId AND same correlationId for every caller.
            var winner = await claims.GetAsync(claimId);
            return Accepted(claimId, winner!.CorrelationId); // it exists: Cosmos just told us so
        }

        // 7b. Done.
        return Accepted(claimId, claim.CorrelationId);
    }

    private static async Task<byte[]> ReadHeaderAsync(UploadedFile file)
    {
        await using var stream = file.OpenRead();
        var header = new byte[FileValidator.HeaderLength];
        var read = await stream.ReadAtLeastAsync(header, header.Length, throwOnEndOfStream: false);
        return header[..read]; // a file shorter than 8 bytes gives a shorter header
    }

    private static async Task<(string FileId, string Sha256)> HashAsync(UploadedFile file)
    {
        await using var stream = file.OpenRead();
        return await FileId.ComputeAsync(stream);
    }

    private static SubmitClaimResult Accepted(Guid claimId, Guid correlationId) => new(claimId, correlationId, []);

    private static SubmitClaimResult Rejected(string error) => new(null, null, [error]);
}