namespace Aegis.Dispatcher.Ports;

// Port: put a message (as JSON) into a queue. Adapter: Azure Storage Queue.
public interface IQueueSender
{
    Task SendAsync(string queueName, object message);
}
