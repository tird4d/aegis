using System.Net;
using System.Text.Json;
using Aegis.Review.Models;

namespace Aegis.Review.Web.Adapters;

public record SubmitResult(Guid? ClaimId, IReadOnlyList<string> Errors);

// The customer form does NOT write anything itself: it calls the HTTP door of module 1, like any other
// client (Bruno, a mobile app). Module 1 stays the only owner of claims and files (D.2).
public class IntakeApi(HttpClient http)
{
    public async Task<SubmitResult> SubmitAsync(ClaimDraft draft)
    {
        using var content = new MultipartFormDataContent
        {
            { new StringContent(draft.Contract!.PolicyNumber), "policyNumber" },
            { new StringContent(draft.Customer.Name), "name" },
            { new StringContent(draft.Customer.Street), "street" },
            { new StringContent(draft.Customer.PostalCode), "postalCode" },
            { new StringContent(draft.Customer.City), "city" },
            { new StringContent(draft.Customer.Email), "email" },
            { new StringContent(draft.Customer.Phone), "phone" },
            { new StringContent(draft.Peril!.Value.ToString()), "peril" },
            { new StringContent(draft.IncidentDate!.Value.ToString("yyyy-MM-dd")), "incidentDate" },
            { new StringContent(draft.Description), "description" },
        };
        foreach (var file in draft.Files)
            content.Add(new ByteArrayContent(file.Content), "files", file.Name);

        using var request = new HttpRequestMessage(HttpMethod.Post, "claims") { Content = content };
        request.Headers.Add("Idempotency-Key", draft.IdempotencyKey);
        using var response = await http.SendAsync(request);

        // 400 = module 1 rejected the claim and says why. Everything else that is not OK throws.
        if (response.StatusCode == HttpStatusCode.BadRequest)
            return new(null, (await response.Content.ReadFromJsonAsync<Rejected>(Json))!.Errors);

        response.EnsureSuccessStatusCode();
        return new((await response.Content.ReadFromJsonAsync<Accepted>(Json))!.ClaimId, []);
    }

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    private record Accepted(Guid ClaimId);
    private record Rejected(IReadOnlyList<string> Errors);
}
