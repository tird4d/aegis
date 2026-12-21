using System.Globalization;
using Aegis.Contracts.Models;
using Aegis.Intake.Handlers;
using Aegis.Intake.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Azure.Functions.Worker;

namespace Aegis.Intake.Functions.Triggers;

// The HTTP door of module 1. No business rules here: HTTP → SubmitClaimRequest → handler → HTTP.
public class SubmitClaimFunction(SubmitClaimHandler handler)
{
    [Function("SubmitClaim")]
    public async Task<IActionResult> Run(
        [HttpTrigger(AuthorizationLevel.Function, "post", Route = "claims")] HttpRequest req)
    {
        if (!req.HasFormContentType)
            return BadRequest("Send the claim as multipart/form-data.");

        var form = await req.ReadFormAsync();

        // Required form fields.
        var policyNumber = form["policyNumber"].ToString();
        var name = form["name"].ToString();
        if (policyNumber == "" || name == "")
            return BadRequest("Fields 'policyNumber' and 'name' are required.");

        if (!Enum.TryParse<PerilType>(form["peril"].ToString(), ignoreCase: true, out var peril))
            return BadRequest("Field 'peril' must be Water, Theft or Fire.");

        // Optional date, always in ISO format: 2026-12-01.
        DateOnly? incidentDate = DateOnly.TryParseExact(
            form["incidentDate"].ToString(), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date)
            ? date
            : null;

        var request = new SubmitClaimRequest(
            IdempotencyKey: req.Headers["Idempotency-Key"].ToString(),
            PolicyNumber: policyNumber,
            Peril: peril,
            IncidentDate: incidentDate,
            Description: Optional(form["description"]),
            Claimant: new Claimant(
                Name: name,
                Street: Optional(form["street"]),
                PostalCode: Optional(form["postalCode"]),
                City: Optional(form["city"]),
                Email: Optional(form["email"]),
                Phone: Optional(form["phone"])),
            Files: form.Files
                .Select(f => new UploadedFile(f.FileName, f.Length, f.OpenReadStream))
                .ToList());

        var result = await handler.HandleAsync(request);

        return result.IsAccepted
            ? new AcceptedResult(location: (string?)null, value: new { claimId = result.ClaimId })
            : new BadRequestObjectResult(new { errors = result.Errors });
    }

    private static string? Optional(Microsoft.Extensions.Primitives.StringValues value) =>
        value.ToString() is { Length: > 0 } text ? text : null;

    private static BadRequestObjectResult BadRequest(string error) =>
        new(new { errors = new[] { error } });
}