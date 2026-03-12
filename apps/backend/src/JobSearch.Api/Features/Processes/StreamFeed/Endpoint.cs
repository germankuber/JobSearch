using System.Text.Json;
using System.Threading.Channels;
using JobSearch.Api.Services.Events;

namespace JobSearch.Api.Features.Processes.StreamFeed;

public static class Endpoint
{
    public static void MapFeedStreamEndpoint(this IEndpointRouteBuilder app) =>
        app.MapGet("/api/processes/{processId:guid}/stream-feed", async (
            Guid processId,
            IFeedProcessingEventService eventService,
            HttpContext context,
            CancellationToken cancellationToken) =>
        {
            context.Response.Headers.Append("Content-Type", "text/event-stream");
            context.Response.Headers.Append("Cache-Control", "no-cache");
            context.Response.Headers.Append("Connection", "keep-alive");

            var channel = Channel.CreateUnbounded<FeedProcessingEvent>();
            eventService.Subscribe(processId, channel);

            try
            {
                await foreach (var evt in channel.Reader.ReadAllAsync(cancellationToken))
                {
                    var json = JsonSerializer.Serialize(evt, new JsonSerializerOptions
                    {
                        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
                    });

                    await context.Response.WriteAsync($"data: {json}\n\n", cancellationToken);
                    await context.Response.Body.FlushAsync(cancellationToken);

                    // If process completed, close the connection
                    if (evt.Type == FeedProcessingEventType.ProcessCompleted)
                    {
                        break;
                    }
                }
            }
            finally
            {
                eventService.Unsubscribe(processId, channel);
                channel.Writer.Complete();
            }
        })
        .WithName(nameof(ProcessesEndpointNames.StreamFeedProcessEvents))
        .WithTags(nameof(ProcessesTags.Processes))
        .Produces(StatusCodes.Status200OK);
}
