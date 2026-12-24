using System.Net.Http.Json;
using Microsoft.AspNetCore.Components.Forms;

namespace Aegis.Review.Web.Adapters;

// What the customer fills in on /claim. Same fields as the Intake API (module 1).
public class ClaimForm
{
    // One key per form, not per click: a retry after a timeout or an error sends the SAME key,
    // so module 1 answers with the same claim (1.13). "Weitere Meldung" creates a new form, so a new key.
    public string IdempotencyKey { get; } = Guid.NewGuid().ToString();

    public string PolicyNumber { get; set; } = "";
    public string Name { get; set; } = "";
    public string? Street { get; set; }
    public string? PostalCode { get; set; }
    public string? City { get; set; }
    public string? Email { get; set; }
    public string? Phone { get; set; }
    public string Peril { get; set; } = "Water";
    public DateOnly? IncidentDate { get; set; }
    public string? Description { get; set; }
}

public record SubmitResult(Guid? ClaimId, IReadOnlyList<string> Errors);

// The customer form does NOT write anything itself: it calls the HTTP door of module 1, like any other
// client (Bruno, a mobile app). Module 1 stays the only owner of claims and files (D.2).
public class IntakeApi(HttpClient http)
{
    public const long MaxFileBytes = 20 * 1024 * 1024;

    public async Task<SubmitResult> SubmitAsync(ClaimForm form, IReadOnlyList<IBrowserFile> files)
    {
        using var content = new MultipartFormDataContent();
        void Add(string name, string? value)
        {
            if (!string.IsNullOrWhiteSpace(value))
                content.Add(new StringContent(value), name);
        }

        Add("policyNumber", form.PolicyNumber);
        Add("name", form.Name);
        Add("street", form.Street);
        Add("postalCode", form.PostalCode);
        Add("city", form.City);
        Add("email", form.Email);
        Add("phone", form.Phone);
        Add("peril", form.Peril);
        Add("incidentDate", form.IncidentDate?.ToString("yyyy-MM-dd"));
        Add("description", form.Description);
        foreach (var file in files)
            content.Add(new StreamContent(file.OpenReadStream(MaxFileBytes)), "files", file.Name);

        using var request = new HttpRequestMessage(HttpMethod.Post, "claims") { Content = content };
        request.Headers.Add("Idempotency-Key", form.IdempotencyKey);
        var response = await http.SendAsync(request);

        if (response.IsSuccessStatusCode)
        {
            var accepted = await response.Content.ReadFromJsonAsync<Accepted>();
            return new(accepted?.ClaimId, []);
        }
        // 400 with {"errors": [...]} from the validator, or plain text for other problems.
        var body = await response.Content.ReadAsStringAsync();
        try
        {
            var rejected = System.Text.Json.JsonSerializer.Deserialize<Rejected>(body, Json);
            if (rejected?.Errors is { Count: > 0 } errors)
                return new(null, errors);
        }
        catch (System.Text.Json.JsonException)
        {
        }
        return new(null, [$"HTTP {(int)response.StatusCode}: {body}"]);
    }

    private static readonly System.Text.Json.JsonSerializerOptions Json = new(System.Text.Json.JsonSerializerDefaults.Web);

    private record Accepted(Guid ClaimId);
    private record Rejected(IReadOnlyList<string>? Errors);
}
