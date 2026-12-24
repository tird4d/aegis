using Aegis.Contracts.Tracing;
using Aegis.Dispatcher.Models;
using Aegis.Dispatcher.Ports;

namespace Aegis.Dispatcher.Handlers;

// The rule of the Dispatcher (Q.6): a step "Completed" in the container of module N
// → one message in the queue of module N+1. Everything else in the Change Feed is ignored.
public class DispatchHandler(IQueueSender queues)
{
    // Returns the steps a message was sent for. onSent runs right after each message, still inside the
    // claim's span, so the trigger's log line belongs to the claim's trace too (I.14).
    // An exception goes up: the trigger retries the whole batch (Q.7). A message may then be sent twice;
    // the next module ignores it, because it checks its own step first (Q.9).
    public async Task<IReadOnlyList<StepChange>> DispatchAsync(
        IReadOnlyList<StepChange> changes, string nextQueue, Func<StepChange, object> createMessage,
        Action<StepChange>? onSent = null)
    {
        var sent = new List<StepChange>();
        foreach (var change in changes.Where(c => c.IsCompletedStep))
        {
            // Continue the trace of the step; the message is created inside, so it carries this span on (I.14).
            using var trace = ClaimTrace.Continue(change.TraceParent, $"Dispatch to {nextQueue}");
            await queues.SendAsync(nextQueue, createMessage(change));
            onSent?.Invoke(change);
            sent.Add(change);
        }
        return sent;
    }
}
