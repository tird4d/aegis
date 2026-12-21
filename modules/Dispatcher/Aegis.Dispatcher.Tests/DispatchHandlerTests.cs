using Aegis.Contracts.Messages;
using Aegis.Contracts.Models;
using Aegis.Dispatcher.Handlers;
using Aegis.Dispatcher.Models;
using Aegis.Dispatcher.Ports;

namespace Aegis.Dispatcher.Tests;

public class DispatchHandlerTests
{
    private readonly FakeQueueSender queues = new();
    private readonly DispatchHandler handler;

    public DispatchHandlerTests()
    {
        handler = new DispatchHandler(queues);
    }

    [Fact]
    public async Task Completed_step_sends_one_message_with_the_same_ids()
    {
        var step = Change("step", "step", StepStatus.Completed);

        await handler.DispatchAsync([step], "claim-received", ToClaimReceived);

        var (queue, message) = Assert.Single(queues.Sent);
        Assert.Equal("claim-received", queue);
        Assert.Equal(new ClaimReceived(step.ClaimId, step.CorrelationId, Version: 1), message);
    }

    [Fact]
    public async Task Other_documents_in_the_change_feed_are_ignored()
    {
        // A claim, a file document and a step that needs attention: none of them moves the claim on.
        StepChange[] changes =
        [
            Change("c1", "claim", Status: null),
            Change("f1", "document", Status: null),
            Change("step", "step", StepStatus.NeedsAttention),
        ];

        var sent = await handler.DispatchAsync(changes, "claim-read", ToClaimReceived);

        Assert.Empty(sent);
        Assert.Empty(queues.Sent);
    }

    [Fact]
    public async Task One_batch_with_steps_of_two_claims_sends_two_messages()
    {
        StepChange[] changes =
        [
            Change("step", "step", StepStatus.Completed),
            Change("c2", "claim", Status: null),
            Change("step", "step", StepStatus.Completed),
        ];

        var sent = await handler.DispatchAsync(changes, "claim-received", ToClaimReceived);

        Assert.Equal(2, sent.Count);
        Assert.Equal(2, queues.Sent.Count);
    }

    // ---------- helpers ----------

    private static object ToClaimReceived(StepChange c) => new ClaimReceived(c.ClaimId, c.CorrelationId, Version: 1);

    private static StepChange Change(string id, string type, StepStatus? Status) =>
        new(id, type, ClaimId: Guid.NewGuid(), CorrelationId: Guid.NewGuid(), Status);

    private class FakeQueueSender : IQueueSender
    {
        public List<(string Queue, object Message)> Sent { get; } = [];

        public Task SendAsync(string queueName, object message)
        {
            Sent.Add((queueName, message));
            return Task.CompletedTask;
        }
    }
}
