using System.Text.Json;
using Aegis.Contracts.Json;
using Aegis.Dispatcher.Ports;
using Azure.Storage.Queues;

namespace Aegis.Dispatcher.Functions.Adapters;

// Adapter: IQueueSender with Azure Storage Queues. Plain JSON (no base64), as the queue triggers expect (host.json).
public class StorageQueueSender(QueueServiceClient queues) : IQueueSender
{
    public async Task SendAsync(string queueName, object message)
    {
        var json = JsonSerializer.Serialize(message, message.GetType(), AegisJson.Options);
        await queues.GetQueueClient(queueName).SendMessageAsync(json);
    }
}
