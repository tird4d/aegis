using Aegis.Dispatcher.Models;
using Aegis.Dispatcher.Ports;

namespace Aegis.Dispatcher.Handlers;

// The rule of the Dispatcher (Q.6): a step "Completed" in the container of module N
// → one message in the queue of module N+1. Everything else in the Change Feed is ignored.
public class DispatchHandler(IQueueSender queues)
{
    // Returns the steps a message was sent for, so the trigger can log them.
    // An exception goes up: the trigger retries the whole batch (Q.7). A message may then be sent twice;
    // the next module ignores it, because it checks its own step first (Q.9).
    public async Task<IReadOnlyList<StepChange>> DispatchAsync(
        IReadOnlyList<StepChange> changes, string nextQueue, Func<StepChange, object> createMessage)
    {
        var sent = new List<StepChange>();
        foreach (var change in changes.Where(c => c.IsCompletedStep))
        {
            await queues.SendAsync(nextQueue, createMessage(change));
            sent.Add(change);
        }
        return sent;
    }
}
