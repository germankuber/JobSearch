using System.Collections.Concurrent;
using System.Threading.Channels;
using JobSearch.Infrastructure.Logging;

namespace JobSearch.Api.Services.Events;

public interface IJobProcessingEventService
{
    void Subscribe(Guid processId, Channel<JobProcessingEvent> channel);
    void Unsubscribe(Guid processId, Channel<JobProcessingEvent> channel);
    Task PublishAsync(JobProcessingEvent evt);
}

public class JobProcessingEventService(IStructuredLogger<JobProcessingEventService> logger) : IJobProcessingEventService
{
    private readonly ConcurrentDictionary<Guid, ConcurrentBag<Channel<JobProcessingEvent>>> _subscribers = new();
    private readonly ConcurrentDictionary<Guid, ConcurrentBag<JobProcessingEvent>> _eventBuffer = new();
    private const int MaxBufferedEvents = 100;

    public void Subscribe(Guid processId, Channel<JobProcessingEvent> channel)
    {
        var channels = _subscribers.GetOrAdd(processId, _ => []);
        channels.Add(channel);

        logger.LogInformationEvent("sse", "subscriber_added",
            ("ProcessId", processId.ToString()),
            ("SubscriberCount", channels.Count));

        // Replay buffered events to new subscriber
        if (_eventBuffer.TryGetValue(processId, out var bufferedEvents))
        {
            var events = bufferedEvents.ToArray();
            logger.LogInformationEvent("sse", "replaying_buffered_events",
                ("ProcessId", processId.ToString()),
                ("EventCount", events.Length));

            foreach (var evt in events)
            {
                try
                {
                    channel.Writer.TryWrite(evt);
                }
                catch
                {
                    // Channel might be closed, ignore
                }
            }
        }
    }

    public void Unsubscribe(Guid processId, Channel<JobProcessingEvent> channel)
    {
        if (_subscribers.TryGetValue(processId, out var channels))
        {
            // ConcurrentBag doesn't support removal, so we recreate without this channel
            var newChannels = new ConcurrentBag<Channel<JobProcessingEvent>>(
                channels.Where(c => c != channel));
            _subscribers.TryUpdate(processId, newChannels, channels);

            logger.LogInformationEvent("sse", "subscriber_removed",
                ("ProcessId", processId.ToString()),
                ("RemainingSubscribers", newChannels.Count));

            // Clean up buffer when process completes (no more subscribers)
            if (newChannels.Count == 0)
            {
                _eventBuffer.TryRemove(processId, out _);
            }
        }
    }

    public async Task PublishAsync(JobProcessingEvent evt)
    {
        // Buffer the event for late subscribers
        var buffer = _eventBuffer.GetOrAdd(evt.ProcessId, _ => []);
        if (buffer.Count < MaxBufferedEvents)
        {
            buffer.Add(evt);
        }

        logger.LogInformationEvent("sse", "publishing_event",
            ("ProcessId", evt.ProcessId.ToString()),
            ("EventType", evt.Type.ToString()),
            ("HasSubscribers", _subscribers.ContainsKey(evt.ProcessId)));

        if (_subscribers.TryGetValue(evt.ProcessId, out var channels))
        {
            var channelCount = channels.Count;
            logger.LogInformationEvent("sse", "writing_to_subscribers",
                ("ProcessId", evt.ProcessId.ToString()),
                ("EventType", evt.Type.ToString()),
                ("SubscriberCount", channelCount));

            foreach (var channel in channels)
            {
                try
                {
                    await channel.Writer.WriteAsync(evt);
                }
                catch (Exception ex)
                {
                    logger.LogWarningEvent("sse", "write_failed",
                        ("ProcessId", evt.ProcessId.ToString()),
                        ("Error", ex.Message));
                }
            }
        }
        else
        {
            logger.LogWarningEvent("sse", "no_subscribers",
                ("ProcessId", evt.ProcessId.ToString()),
                ("EventType", evt.Type.ToString()),
                ("BufferedEvents", buffer.Count));
        }
    }
}
