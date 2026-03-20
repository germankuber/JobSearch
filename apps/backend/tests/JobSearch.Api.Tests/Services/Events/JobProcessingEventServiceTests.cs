using System.Threading.Channels;
using JobSearch.Api.Services.Events;
using JobSearch.Infrastructure.Logging;
using Moq;
using Shouldly;

namespace JobSearch.Api.Tests.Services.Events;

public class JobProcessingEventServiceTests
{
    private readonly Mock<IStructuredLogger<JobProcessingEventService>> _mockLogger;
    private readonly JobProcessingEventService _service;

    public JobProcessingEventServiceTests()
    {
        _mockLogger = new Mock<IStructuredLogger<JobProcessingEventService>>();
        _service = new JobProcessingEventService(_mockLogger.Object);
    }

    [Fact]
    public async Task PublishAsync_WithNoSubscribers_ShouldBufferEvent()
    {
        // Arrange
        var processId = Guid.NewGuid();
        var evt = new JobProcessingEvent(
            JobProcessingEventType.ProcessStarted,
            processId,
            Message: "Test message");

        // Act
        await _service.PublishAsync(evt);

        // Assert - event should be buffered (verify by subscribing and checking replay)
        var channel = Channel.CreateUnbounded<JobProcessingEvent>();
        _service.Subscribe(processId, channel);

        var receivedEvent = await channel.Reader.ReadAsync();
        receivedEvent.Type.ShouldBe(JobProcessingEventType.ProcessStarted);
        receivedEvent.ProcessId.ShouldBe(processId);
        receivedEvent.Message.ShouldBe("Test message");
    }

    [Fact]
    public async Task PublishAsync_WithSubscriber_ShouldDeliverEvent()
    {
        // Arrange
        var processId = Guid.NewGuid();
        var channel = Channel.CreateUnbounded<JobProcessingEvent>();
        _service.Subscribe(processId, channel);

        var evt = new JobProcessingEvent(
            JobProcessingEventType.JobApplied,
            processId,
            AppliedCount: 5,
            Message: "Applied to job");

        // Act
        await _service.PublishAsync(evt);

        // Assert
        var receivedEvent = await channel.Reader.ReadAsync();
        receivedEvent.Type.ShouldBe(JobProcessingEventType.JobApplied);
        receivedEvent.AppliedCount.ShouldBe(5);
    }

    [Fact]
    public async Task PublishAsync_WithMultipleSubscribers_ShouldDeliverToAll()
    {
        // Arrange
        var processId = Guid.NewGuid();
        var channel1 = Channel.CreateUnbounded<JobProcessingEvent>();
        var channel2 = Channel.CreateUnbounded<JobProcessingEvent>();
        _service.Subscribe(processId, channel1);
        _service.Subscribe(processId, channel2);

        var evt = new JobProcessingEvent(
            JobProcessingEventType.ProcessCompleted,
            processId,
            Message: "Completed");

        // Act
        await _service.PublishAsync(evt);

        // Assert
        var event1 = await channel1.Reader.ReadAsync();
        var event2 = await channel2.Reader.ReadAsync();

        event1.Type.ShouldBe(JobProcessingEventType.ProcessCompleted);
        event2.Type.ShouldBe(JobProcessingEventType.ProcessCompleted);
    }

    [Fact]
    public async Task Subscribe_ShouldReplayBufferedEvents()
    {
        // Arrange
        var processId = Guid.NewGuid();
        var events = new[]
        {
            new JobProcessingEvent(JobProcessingEventType.ProcessStarted, processId, Message: "Start"),
            new JobProcessingEvent(JobProcessingEventType.JobApplied, processId, AppliedCount: 1),
            new JobProcessingEvent(JobProcessingEventType.JobApplied, processId, AppliedCount: 2),
        };

        // Buffer events before subscribing
        foreach (var evt in events)
        {
            await _service.PublishAsync(evt);
        }

        // Act
        var channel = Channel.CreateUnbounded<JobProcessingEvent>();
        _service.Subscribe(processId, channel);

        // Assert - all buffered events should be replayed (order may vary due to ConcurrentBag)
        var replayedEvents = new List<JobProcessingEvent>();
        while (channel.Reader.TryRead(out var evt))
        {
            replayedEvents.Add(evt);
        }

        replayedEvents.Count.ShouldBe(3);
        replayedEvents.ShouldContain(e => e.Type == JobProcessingEventType.ProcessStarted);
        replayedEvents.ShouldContain(e => e.AppliedCount == 1);
        replayedEvents.ShouldContain(e => e.AppliedCount == 2);
    }

    [Fact]
    public async Task Unsubscribe_ShouldStopReceivingEvents()
    {
        // Arrange
        var processId = Guid.NewGuid();
        var channel = Channel.CreateUnbounded<JobProcessingEvent>();
        _service.Subscribe(processId, channel);

        // Act
        _service.Unsubscribe(processId, channel);

        await _service.PublishAsync(new JobProcessingEvent(
            JobProcessingEventType.JobApplied,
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
        var channel1 = Channel.CreateUnbounded<JobProcessingEvent>();
        var channel2 = Channel.CreateUnbounded<JobProcessingEvent>();

        _service.Subscribe(processId1, channel1);
        _service.Subscribe(processId2, channel2);

        var evt1 = new JobProcessingEvent(JobProcessingEventType.JobApplied, processId1, Message: "Process 1");
        var evt2 = new JobProcessingEvent(JobProcessingEventType.JobError, processId2, Error: "Process 2 error");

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
    public async Task PublishAsync_WithAppliedJob_ShouldIncludeJobData()
    {
        // Arrange
        var processId = Guid.NewGuid();
        var channel = Channel.CreateUnbounded<JobProcessingEvent>();
        _service.Subscribe(processId, channel);

        var appliedJob = new AppliedJobEvent(
            Guid.NewGuid(),
            "https://linkedin.com/jobs/123",
            "Software Engineer",
            "Acme Corp",
            "Applied",
            DateTime.UtcNow);

        var evt = new JobProcessingEvent(
            JobProcessingEventType.JobApplied,
            processId,
            AppliedJob: appliedJob,
            AppliedCount: 1);

        // Act
        await _service.PublishAsync(evt);

        // Assert
        var received = await channel.Reader.ReadAsync();
        received.AppliedJob.ShouldNotBeNull();
        received.AppliedJob.JobTitle.ShouldBe("Software Engineer");
        received.AppliedJob.Company.ShouldBe("Acme Corp");
        received.AppliedJob.Status.ShouldBe("Applied");
    }

    [Fact]
    public async Task PublishAsync_AllEventTypes_ShouldBeDelivered()
    {
        // Arrange
        var processId = Guid.NewGuid();
        var channel = Channel.CreateUnbounded<JobProcessingEvent>();
        _service.Subscribe(processId, channel);

        var eventTypes = new[]
        {
            JobProcessingEventType.ProcessStarted,
            JobProcessingEventType.JobProcessing,
            JobProcessingEventType.JobApplied,
            JobProcessingEventType.JobNeedsAnswers,
            JobProcessingEventType.JobAlreadyApplied,
            JobProcessingEventType.JobSkipped,
            JobProcessingEventType.JobError,
            JobProcessingEventType.PageChanged,
            JobProcessingEventType.ProcessCompleted
        };

        // Act
        foreach (var eventType in eventTypes)
        {
            await _service.PublishAsync(new JobProcessingEvent(eventType, processId));
        }

        // Assert
        var receivedTypes = new List<JobProcessingEventType>();
        while (channel.Reader.TryRead(out var evt))
        {
            receivedTypes.Add(evt.Type);
        }

        receivedTypes.ShouldBe(eventTypes);
    }

    [Fact]
    public async Task PublishAsync_WithPaginationData_ShouldIncludePageInfo()
    {
        // Arrange
        var processId = Guid.NewGuid();
        var channel = Channel.CreateUnbounded<JobProcessingEvent>();
        _service.Subscribe(processId, channel);

        var evt = new JobProcessingEvent(
            JobProcessingEventType.PageChanged,
            processId,
            CurrentPage: 5,
            TotalProcessed: 100,
            AppliedCount: 25,
            SkippedCount: 10,
            Message: "Processing page 5");

        // Act
        await _service.PublishAsync(evt);

        // Assert
        var received = await channel.Reader.ReadAsync();
        received.CurrentPage.ShouldBe(5);
        received.TotalProcessed.ShouldBe(100);
        received.AppliedCount.ShouldBe(25);
        received.SkippedCount.ShouldBe(10);
    }

    [Fact]
    public async Task PublishAsync_JobNeedsAnswers_ShouldIncludeCount()
    {
        // Arrange
        var processId = Guid.NewGuid();
        var channel = Channel.CreateUnbounded<JobProcessingEvent>();
        _service.Subscribe(processId, channel);

        var evt = new JobProcessingEvent(
            JobProcessingEventType.JobNeedsAnswers,
            processId,
            NeedsAnswersCount: 3,
            Message: "Job requires additional information");

        // Act
        await _service.PublishAsync(evt);

        // Assert
        var received = await channel.Reader.ReadAsync();
        received.Type.ShouldBe(JobProcessingEventType.JobNeedsAnswers);
        received.NeedsAnswersCount.ShouldBe(3);
    }
}
