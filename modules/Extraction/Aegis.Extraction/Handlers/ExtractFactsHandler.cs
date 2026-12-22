using Aegis.Contracts.Messages;
using Aegis.Contracts.Models;
using Aegis.Contracts.Readers;
using Aegis.Extraction.Models;
using Aegis.Extraction.Ports;
using Aegis.Extraction.Rules;

namespace Aegis.Extraction.Handlers;

// Module 4: turns the safe text of every file into structured facts (4.1, 4.2).
public class ExtractFactsHandler(
    IRedactedResults redacted,    // window of module 3: safe files, safe text, form (D.9)
    IReadResults readResults,     // window of module 2: only to count photos (spec 05, decision A)
    ILlmClient llm,               // Azure OpenAI
    IExtractionStore store)       // Cosmos "extractions"
{
    public async Task HandleAsync(ClaimRedacted message)
    {
        var claimId = message.ClaimId;

        // 1. Already done? Then this is a repeated message: do nothing (Q.9).
        if (await store.GetStepAsync(claimId) is { Status: StepStatus.Completed })
            return;

        var form = await redacted.GetFormAsync(claimId)
            ?? throw new InvalidOperationException($"Safe form of claim {claimId} not found.");
        var done = (await store.GetFilesAsync(claimId)).Select(f => f.Id).ToHashSet();

        // 2. Every safe file not extracted yet: one file at a time, saved right away (4.3).
        //    A retry after a crash does not pay for the same LLM calls again.
        foreach (var file in await redacted.GetFilesAsync(claimId))
        {
            if (done.Contains(file.Id))
                continue;
            var text = await redacted.ReadSafeTextAsync(file.SafePath);
            await store.SaveFileAsync(await ExtractAsync(claimId, file, text));
        }

        // 3. Photos (no text, module 2) only count as "exists"; never sent to a model (4.8).
        var now = DateTimeOffset.UtcNow;
        foreach (var photo in (await readResults.GetDocumentsAsync(claimId)).Where(d => d.Outcome == ReadOutcome.NoText))
        {
            if (!done.Contains(photo.Id))
                await store.SaveFileAsync(new FileExtraction(photo.Id, claimId, photo.FileName, DocumentType.Photo,
                    null, null, null, Unverified: [], PromptVersion: null, Model: null, 0, 0, now));
        }

        // 4. All files together → ClaimFacts (C#, no LLM), then the step.
        var facts = FactsBuilder.Build(claimId, form, await store.GetFilesAsync(claimId), now);
        await store.SaveFactsAsync(facts);
        await store.SaveStepAsync(new ClaimStep("step", claimId, message.CorrelationId, StepStatus.Completed,
            Reason: null, Attempts: 1, FinishedAt: now));
    }

    // Classify → extract with the schema of the type → grounding.
    private async Task<FileExtraction> ExtractAsync(Guid claimId, SafeFileRecord file, string text)
    {
        var classifyPrompt = PromptLibrary.Get("classify");
        var classified = await llm.CompleteAsync<Classification>(PromptLibrary.BuildRequest(classifyPrompt, text));

        // The model must not choose Photo for a document with text; if it does, we treat it as unknown.
        var type = classified.Output.DocumentType is DocumentType.Photo ? DocumentType.Other : classified.Output.DocumentType;

        var unverified = new List<string>();
        InvoiceFacts? invoice = null;
        ReceiptFacts? receipt = null;
        PoliceReportFacts? policeReport = null;
        var versions = classifyPrompt.Version;
        var (model, inputTokens, outputTokens) = (classified.Model, classified.InputTokens, classified.OutputTokens);

        // Other and Sensitive: no extraction (4.5, 4.6). Local function: one call + bookkeeping.
        async Task<T> Extract<T>(string promptName)
        {
            var prompt = PromptLibrary.Get(promptName);
            var result = await llm.CompleteAsync<T>(PromptLibrary.BuildRequest(prompt, text));
            versions += " " + prompt.Version;
            inputTokens += result.InputTokens;
            outputTokens += result.OutputTokens;
            return result.Output;
        }

        switch (type)
        {
            case DocumentType.Invoice or DocumentType.Estimate:
                invoice = Grounding.Check(await Extract<InvoiceFacts>("invoice"), text, unverified);
                break;
            case DocumentType.Receipt:
                receipt = Grounding.Check(await Extract<ReceiptFacts>("receipt"), text, unverified);
                break;
            case DocumentType.PoliceReport:
                policeReport = Grounding.Check(await Extract<PoliceReportFacts>("police_report"), text, unverified);
                break;
        }

        return new FileExtraction(file.Id, claimId, file.FileName, type, invoice, receipt, policeReport,
            unverified, versions, model, inputTokens, outputTokens, DateTimeOffset.UtcNow);
    }
}
