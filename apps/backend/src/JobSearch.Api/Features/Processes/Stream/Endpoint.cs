using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading.Channels;
using JobSearch.Api.Services.Events;

namespace JobSearch.Api.Features.Processes.Stream;

public static class Endpoint
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Converters = { new JsonStringEnumConverter() }
    };

    public static void MapProcessStreamEndpoint(this IEndpointRouteBuilder app) =>
        app.MapGet("/api/processes/{processId:guid}/stream", async (
            Guid processId,
            IJobProcessingEventService eventService,
            HttpContext context,
            CancellationToken cancellationToken) =>
        {
            context.Response.Headers.Append("Content-Type", "text/event-stream");
            context.Response.Headers.Append("Cache-Control", "no-cache");
            context.Response.Headers.Append("Connection", "keep-alive");

            var channel = Channel.CreateUnbounded<JobProcessingEvent>();
            eventService.Subscribe(processId, channel);

            try
            {
                await foreach (var evt in channel.Reader.ReadAllAsync(cancellationToken))
                {
                    var json = JsonSerializer.Serialize(evt, JsonOptions);

                    await context.Response.WriteAsync($"data: {json}\n\n", cancellationToken);
                    await context.Response.Body.FlushAsync(cancellationToken);

                    // If process completed, close the connection
                    if (evt.Type == JobProcessingEventType.ProcessCompleted)
                    {
                        break;
                    }
                }
            }
            catch (OperationCanceledException)
            {
                // Client disconnected - this is normal, no action needed
            }
            finally
            {
                eventService.Unsubscribe(processId, channel);
                channel.Writer.Complete();
            }
        })
        .WithName("StreamProcessEvents")
        .WithTags("Processes")
        .Produces(StatusCodes.Status200OK);
}
