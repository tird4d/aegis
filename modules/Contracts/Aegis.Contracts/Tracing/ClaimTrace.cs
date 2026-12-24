using System.Diagnostics;

namespace Aegis.Contracts.Tracing;

// One trace per claim, from the form to the agent (I.14).
// HTTP passes the trace by itself (header "traceparent"). Our pipeline passes DATA (step document →
// Change Feed → queue message), so the trace id travels inside the data: the field TraceParent.
// Only System.Diagnostics (part of .NET), no Azure SDK: allowed in Contracts.
public static class ClaimTrace
{
    // The name the hosts register with AddSource, so these spans are exported.
    public const string SourceName = "Aegis";

    private static readonly ActivitySource Source = new(SourceName);

    // The current trace in W3C format "00-<traceId>-<spanId>-01", or null when nothing is traced.
    public static string? Current => Activity.Current?.Id;

    // Starts a span as a CHILD of traceParent, so it joins the claim's trace. Without one: a new trace.
    // The span ends when it is disposed: use it with "using".
    public static Activity? Continue(string? traceParent, string name) =>
        ActivityContext.TryParse(traceParent, null, out var parent)
            ? Source.StartActivity(name, ActivityKind.Consumer, parent)
            : Source.StartActivity(name, ActivityKind.Consumer);

    // The CorrelationId of a new claim: the id of the current trace (both are 16 bytes).
    // Then CorrelationId in Cosmos = operation_Id in Application Insights (without dashes).
    public static Guid NewCorrelationId() =>
        Activity.Current is { } activity
            ? Guid.ParseExact(activity.TraceId.ToHexString(), "N")
            : Guid.NewGuid();
}
