using Aegis.Review.Models;
using Microsoft.AspNetCore.Components;

namespace Aegis.Review.Web.Components.Panels;

// Base of every panel on the detail page: it gets the loaded claim and can ask the page to reload.
public abstract class ReviewPanel : ComponentBase
{
    [Parameter, EditorRequired] public ClaimReview Review { get; set; } = null!;
    [Parameter] public EventCallback Changed { get; set; }
}

// One section of the detail page.
public record PanelInfo(string Title, Type Component, string CssClass = "");

// The one list of panels, in display order. Extension point of module 7: a new section
// (e.g. an AI chat about the claim, similar claims, the policy text) = one component + one line here.
public static class ReviewPanels
{
    public static readonly IReadOnlyList<PanelInfo> All =
    [
        new("Agent recommendation", typeof(RecommendationPanel)),
        new("Claim facts", typeof(FactsPanel)),
        new("Tool results", typeof(ToolsPanel), "wide"),
        new("Decision", typeof(DecisionPanel), "wide"),
    ];
}
