using System.Threading.Channels;
using JobSearch.Api.Services.Events;
using JobSearch.Data.Models;
using JobSearch.Infrastructure.Logging;
using Moq;
using Shouldly;

namespace JobSearch.Api.Tests.Services.Events;

public class FeedProcessingEventServiceTests
{
    private readonly Mock<IStructuredLogger<FeedProcessingEventService>> _mockLogger;
    private readonly FeedProcessingEventService _service;

    public FeedProcessingEventServiceTests()
    {
        _mockLogger = new Mock<IStructuredLogger<FeedProcessingEventService>>();
        _service = new FeedProcessingEventService(_mockLogger.Object);
    }

    [Fact]
    public async Task PublishAsync_WithNoSubscribers_ShouldBufferEvent()
    {
        // Arrange
        var processId = Guid.NewGuid();
        var evt = new FeedProcessingEvent(
            FeedProcessingEventType.ProcessStarted,
            processId,
            Message: "Test message");

        // Act
        await _service.PublishAsync(evt);

        // Assert - event should be buffered (we verify by subscribing and checking replay)
        var channel = Channel.CreateUnbounded<FeedProcessingEvent>();
        _service.Subscribe(processId, channel);

        var receivedEvent = await channel.Reader.ReadAsync();
        receivedEvent.Type.ShouldBe(FeedProcessingEventType.ProcessStarted);
        receivedEvent.ProcessId.ShouldBe(processId);
        receivedEvent.Message.ShouldBe("Test message");
    }

    [Fact]
    public async Task PublishAsync_WithSubscriber_ShouldDeliverEvent()
    {
        // Arrange
        var processId = Guid.NewGuid();
        var channel = Channel.CreateUnbounded<FeedProcessingEvent>();
        _service.Subscribe(processId, channel);

        var evt = new FeedProcessingEvent(
            FeedProcessingEventType.PostExecuted,
            processId,
            ExecutedCount: 5,
            Message: "Executed post");

        // Act
        await _service.PublishAsync(evt);

        // Assert
        var receivedEvent = await channel.Reader.ReadAsync();
        receivedEvent.Type.ShouldBe(FeedProcessingEventType.PostExecuted);
        receivedEvent.ExecutedCount.ShouldBe(5);
    }

    [Fact]
    public async Task PublishAsync_WithMultipleSubscribers_ShouldDeliverToAll()
    {
        // Arrange
        var processId = Guid.NewGuid();
        var channel1 = Channel.CreateUnbounded<FeedProcessingEvent>();
        var channel2 = Channel.CreateUnbounded<FeedProcessingEvent>();
        _service.Subscribe(processId, channel1);
        _service.Subscribe(processId, channel2);

        var evt = new FeedProcessingEvent(
            FeedProcessingEventType.ProcessCompleted,
            processId,
            Message: "Completed");

        // Act
        await _service.PublishAsync(evt);

        // Assert
        var event1 = await channel1.Reader.ReadAsync();
        var event2 = await channel2.Reader.ReadAsync();

        event1.Type.ShouldBe(FeedProcessingEventType.ProcessCompleted);
        event2.Type.ShouldBe(FeedProcessingEventType.ProcessCompleted);
    }

    [Fact]
    public async Task Subscribe_ShouldReplayBufferedEvents()
    {
        // Arrange
        var processId = Guid.NewGuid();
        var events = new[]
        {
            new FeedProcessingEvent(FeedProcessingEventType.ProcessStarted, processId, Message: "Start"),
            new FeedProcessingEvent(FeedProcessingEventType.PostExecuted, processId, ExecutedCount: 1),
            new FeedProcessingEvent(FeedProcessingEventType.PostExecuted, processId, ExecutedCount: 2),
        };

        // Buffer events before subscribing
        foreach (var evt in events)
        {
            await _service.PublishAsync(evt);
        }

        // Act
        var channel = Channel.CreateUnbounded<FeedProcessingEvent>();
        _service.Subscribe(processId, channel);

        // Assert - all buffered events should be replayed (order may vary due to ConcurrentBag)
        var replayedEvents = new List<FeedProcessingEvent>();
        while (channel.Reader.TryRead(out var evt))
        {
            replayedEvents.Add(evt);
        }

        replayedEvents.Count.ShouldBe(3);
        replayedEvents.ShouldContain(e => e.Type == FeedProcessingEventType.ProcessStarted);
        replayedEvents.ShouldContain(e => e.ExecutedCount == 1);
        replayedEvents.ShouldContain(e => e.ExecutedCount == 2);
    }

    [Fact]
    public async Task Unsubscribe_ShouldStopReceivingEvents()
    {
        // Arrange
        var processId = Guid.NewGuid();
        var channel = Channel.CreateUnbounded<FeedProcessingEvent>();
        _service.Subscribe(processId, channel);

        // Act
        _service.Unsubscribe(processId, channel);

        await _service.PublishAsync(new FeedProcessingEvent(
            FeedProcessingEventType.PostExecuted,
            processId));

        // Assert - channel should not receive new events after unsubscribe
        var hasEvent = channel.Reader.TryRead(out _);
        hasEvent.ShouldBeFalse();
    }

    [Fact]
    public async Task PublishAsync_DifferentProcessIds_ShouldNotCrossDeliver()
    {
        // Arrange
        var processId1 = Guid.NewGuid();
        var processId2 = Guid.NewGuid();
        var channel1 = Channel.CreateUnbounded<FeedProcessingEvent>();
        var channel2 = Channel.CreateUnbounded<FeedProcessingEvent>();

        _service.Subscribe(processId1, channel1);
        _service.Subscribe(processId2, channel2);

        var evt1 = new FeedProcessingEvent(FeedProcessingEventType.PostExecuted, processId1, Message: "Process 1");
        var evt2 = new FeedProcessingEvent(FeedProcessingEventType.PostError, processId2, Error: "Process 2 error");

        // Act
        await _service.PublishAsync(evt1);
        await _service.PublishAsync(evt2);

        // Assert
        var received1 = await channel1.Reader.ReadAsync();
        var received2 = await channel2.Reader.ReadAsync();

        received1.Message.ShouldBe("Process 1");
        received1.ProcessId.ShouldBe(processId1);

        received2.Error.ShouldBe("Process 2 error");
        received2.ProcessId.ShouldBe(processId2);

        // Verify no cross-delivery
        channel1.Reader.TryRead(out _).ShouldBeFalse();
        channel2.Reader.TryRead(out _).ShouldBeFalse();
    }

    [Fact]
    public async Task PublishAsync_WithFeedPost_ShouldIncludeFeedPostData()
    {
        // Arrange
        var processId = Guid.NewGuid();
        var channel = Channel.CreateUnbounded<FeedProcessingEvent>();
        _service.Subscribe(processId, channel);

        var feedPost = new FeedPostEvent(
            Guid.NewGuid(),
            "urn:li:activity:123456",
            "Test post content",
            LinkedInFeedActionType.Like,
            LinkedInProcessedFeedPostStatus.Executed,
            DateTime.UtcNow);

        var evt = new FeedProcessingEvent(
            FeedProcessingEventType.PostExecuted,
            processId,
            FeedPost: feedPost,
            ExecutedCount: 1);

        // Act
        await _service.PublishAsync(evt);

        // Assert
        var received = await channel.Reader.ReadAsync();
        received.FeedPost.ShouldNotBeNull();
        received.FeedPost.PostUrn.ShouldBe("urn:li:activity:123456");
        received.FeedPost.ActionType.ShouldBe(LinkedInFeedActionType.Like);
        received.FeedPost.Status.ShouldBe(LinkedInProcessedFeedPostStatus.Executed);
    }

    [Fact]
    public async Task PublishAsync_AllEventTypes_ShouldBeDelivered()
    {
        // Arrange
        var processId = Guid.NewGuid();
        var channel = Channel.CreateUnbounded<FeedProcessingEvent>();
        _service.Subscribe(processId, channel);

        var eventTypes = new[]
        {
            FeedProcessingEventType.ProcessStarted,
            FeedProcessingEventType.PostProcessing,
            FeedProcessingEventType.PostExecuted,
            FeedProcessingEventType.PostPendingApproval,
            FeedProcessingEventType.PostSkipped,
            FeedProcessingEventType.PostError,
            FeedProcessingEventType.Scrolling,
            FeedProcessingEventType.ProcessCompleted
        };

        // Act
        foreach (var eventType in eventTypes)
        {
            await _service.PublishAsync(new FeedProcessingEvent(eventType, processId));
        }

        // Assert
        var receivedTypes = new List<FeedProcessingEventType>();
        while (channel.Reader.TryRead(out var evt))
        {
            receivedTypes.Add(evt.Type);
        }

        receivedTypes.ShouldBe(eventTypes);
    }
}
