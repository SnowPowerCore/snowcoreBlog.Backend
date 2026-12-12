using MassTransit;
using snowcoreBlog.Backend.Push.Core.Contracts;

namespace snowcoreBlog.Backend.ReadersManagement.Services;

/// <summary>
/// Publishes generic ntfy push messages onto the bus (backend-push consumes
/// <see cref="SendGenericPush"/>), mirroring the AdminEmailPublisher flow:
/// publishers only enqueue, delivery happens in the Push worker service.
/// </summary>
public sealed class ReaderPushPublisher(IPublishEndpoint publishEndpoint)
{
    public async Task SendTestPushAsync(string topic, string subject, string content, CancellationToken ct = default) =>
        publishEndpoint.Publish(new SendGenericPush
        {
            Topic = topic,
            Subject = subject,
            Content = content,
            Tags = ["snowcore"],
        }, ct);
}