using System.Collections.Concurrent;
using System.Threading.Channels;
using JobSearch.Infrastructure.Logging;

namespace JobSearch.Api.Services.Events;

public interface IFeedProcessingEventService
{
    void Subscribe(Guid processId, Channel<FeedProcessingEvent> channel);
    void Unsubscribe(Guid processId, Channel<FeedProcessingEvent> channel);
    Task PublishAsync(FeedProcessingEvent evt);
}

public class FeedProcessingEventService(IStructuredLogger<FeedProcessingEventService> logger) : IFeedProcessingEventService
{
    private readonly ConcurrentDictionary<Guid, ConcurrentBag<Channel<FeedProcessingEvent>>> _subscribers = new();
    private readonly ConcurrentDictionary<Guid, ConcurrentBag<FeedProcessingEvent>> _eventBuffer = new();
    private const int MaxBufferedEvents = 100;

    public void Subscribe(Guid processId, Channel<FeedProcessingEvent> channel)
    {
        var channels = _subscribers.GetOrAdd(processId, _ => []);
        channels.Add(channel);

        logger.LogInformationEvent("feed-sse", "subscriber_added",
            ("ProcessId", processId.ToString()),
            ("SubscriberCount", channels.Count));

        // Replay buffered events to new subscriber
        if (_eventBuffer.TryGetValue(processId, out var bufferedEvents))
        {
            var events = bufferedEvents.ToArray();
            logger.LogInformationEvent("feed-sse", "replaying_buffered_events",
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

    public void Unsubscribe(Guid processId, Channel<FeedProcessingEvent> channel)
    {
        if (_subscribers.TryGetValue(processId, out var channels))
        {
            var newChannels = new ConcurrentBag<Channel<FeedProcessingEvent>>(
                channels.Where(c => c != channel));
            _subscribers.TryUpdate(processId, newChannels, channels);

            logger.LogInformationEvent("feed-sse", "subscriber_removed",
                ("ProcessId", processId.ToString()),
                ("RemainingSubscribers", newChannels.Count));

            if (newChannels.Count == 0)
            {
                _eventBuffer.TryRemove(processId, out _);
            }
        }
    }

    public async Task PublishAsync(FeedProcessingEvent evt)
    {
        var buffer = _eventBuffer.GetOrAdd(evt.ProcessId, _ => []);
        if (buffer.Count < MaxBufferedEvents)
        {
            buffer.Add(evt);
        }

        logger.LogInformationEvent("feed-sse", "publishing_event",
            ("ProcessId", evt.ProcessId.ToString()),
            ("EventType", evt.Type.ToString()),
            ("HasSubscribers", _subscribers.ContainsKey(evt.ProcessId)));

        if (_subscribers.TryGetValue(evt.ProcessId, out var channels))
        {
            logger.LogInformationEvent("feed-sse", "writing_to_subscribers",
                ("ProcessId", evt.ProcessId.ToString()),
                ("EventType", evt.Type.ToString()),
                ("SubscriberCount", channels.Count));

            foreach (var channel in channels)
            {
                try
                {
                    await channel.Writer.WriteAsync(evt);
                }
                catch (Exception ex)
                {
                    logger.LogWarningEvent("feed-sse", "write_failed",
                        ("ProcessId", evt.ProcessId.ToString()),
                        ("Error", ex.Message));
                }
            }
        }
    }
}
