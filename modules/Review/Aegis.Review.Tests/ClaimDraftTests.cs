using System.Text.Json;
using Aegis.Contracts.Json;
using Aegis.Contracts.Models;
using Aegis.Review.Models;
using Aegis.Review.Rules;

namespace Aegis.Review.Tests;

// The customer form (spec 09, small version): what the customer must fill in, and which files are accepted.
public class ClaimDraftTests
{
    private static readonly DateOnly Today = new(2026, 12, 25);
    private static readonly Contract House = new("POL-1001", "Wohngebäude", new(2026, 1, 1), new(2026, 12, 31), [PerilType.Water, PerilType.Fire], 500);
    private static readonly Contract Burglary = new("POL-1002", "Einbruch", new(2026, 1, 1), new(2026, 12, 31), [PerilType.Theft], 250);
    private readonly ClaimDraft draft = new(new Customer("Petra Beispiel", "Musterweg 4", "50667", "Köln", "p@example.com", "1", [House, Burglary]));

    [Fact]
    public void Empty_draft_cannot_leave_any_step()
    {
        Assert.Single(DraftRules.Missing(draft, DraftStep.Contract, Today));
        Assert.Equal(3, DraftRules.Missing(draft, DraftStep.Incident, Today).Count);
        Assert.Single(DraftRules.Missing(draft, DraftStep.Documents, Today));
    }

    [Theory]
    [InlineData(25, 0)]   // today is fine
    [InlineData(26, 1)]   // tomorrow is not
    public void Incident_date_must_not_be_in_the_future(int day, int errors)
    {
        draft.Choose(House);
        (draft.Peril, draft.IncidentDate, draft.Description) = (PerilType.Water, new DateOnly(2026, 12, day), "Rohrbruch");

        Assert.Equal(errors, DraftRules.Missing(draft, DraftStep.Incident, Today).Count);
    }

    [Fact]
    public void Changing_the_contract_drops_a_peril_it_does_not_cover()
    {
        draft.Choose(House);
        draft.Peril = PerilType.Water;

        draft.Choose(Burglary);
        Assert.Equal(PerilType.Theft, draft.Peril);   // the only one, so already chosen

        draft.Choose(House);
        Assert.Null(draft.Peril);
    }

    [Theory]
    [InlineData("rechnung.PDF", 100, true)]
    [InlineData("programm.exe", 100, false)]
    [InlineData("leer.pdf", 0, false)]
    [InlineData("gross.jpg", DraftRules.MaxFileBytes + 1, false)]
    public void Only_small_pdf_and_images_are_accepted(string name, long size, bool accepted) =>
        Assert.Equal(accepted, DraftRules.Reject(draft, name, size) is null);

    [Fact]
    public void File_number_eleven_is_rejected()
    {
        for (byte i = 0; i < DraftRules.MaxFiles; i++)
            Assert.True(DraftRules.Add(draft, new($"{i}.pdf", [i])));

        Assert.NotNull(DraftRules.Reject(draft, "11.pdf", 1));
    }

    [Fact]
    public void Same_content_is_added_once()
    {
        Assert.True(DraftRules.Add(draft, new("a.pdf", [1, 2])));
        Assert.False(DraftRules.Add(draft, new("kopie.pdf", [1, 2])));
        Assert.Single(draft.Files);
    }

    // The contracts on the customer's cards must say the same as the policies the agent checks (module 6).
    [Fact]
    public void Demo_contracts_match_the_policies()
    {
        var customers = JsonSerializer.Deserialize<List<Customer>>(File.ReadAllText("demo-customers.json"), AegisJson.Options)!;
        var policies = JsonSerializer.Deserialize<List<Contract>>(File.ReadAllText("policies.json"), AegisJson.Options)!
            .ToDictionary(p => p.PolicyNumber);

        Assert.All(customers.SelectMany(c => c.Contracts), contract =>
        {
            var policy = policies[contract.PolicyNumber];
            Assert.Equal((policy.ValidFrom, policy.ValidTo, policy.Deductible), (contract.ValidFrom, contract.ValidTo, contract.Deductible));
            Assert.Equal(policy.CoveredPerils, contract.CoveredPerils);
        });
    }
}
