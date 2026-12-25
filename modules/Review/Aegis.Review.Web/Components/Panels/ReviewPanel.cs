using Aegis.Review.Models;
using Microsoft.AspNetCore.Components;

namespace Aegis.Review.Web.Components.Panels;

// Base of every panel on the detail page. All panels share one workspace: when the human opens a file or
// leaves out an invoice in one panel, it calls Refresh and the page draws all panels again.
public abstract class ReviewPanel : ComponentBase
{
    [Parameter, EditorRequired] public ReviewWorkspace Workspace { get; set; } = null!;
    [Parameter] public EventCallback Refresh { get; set; }   // the workspace changed: draw again
    [Parameter] public EventCallback Saved { get; set; }     // the decision is stored: load again

    protected ClaimReview Review => Workspace.Review;
    protected bool IsDecided => Review.Decision is not null;
}

// The one list of panels, in display order. Extension point of module 7: a new section
// (e.g. an AI chat about the claim, similar claims, the policy text) = one component + one line here.
public static class ReviewPanels
{
    public static readonly IReadOnlyList<Type> All =
    [
        typeof(OverviewPanel),
        typeof(ChecksPanel),
        typeof(DocumentsPanel),
        typeof(PayoutPanel),
        typeof(DecisionPanel),
        typeof(HistoryPanel),
    ];
}
