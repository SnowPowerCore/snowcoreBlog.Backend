using FluentValidation;
using MassTransit;
using MaybeResults;
using Microsoft.Extensions.Options;
using NtfyCator;
using NtfyCator.Messages;
using snowcoreBlog.Backend.Push.Core.Contracts;
using snowcoreBlog.Backend.Push.Extensions;
using snowcoreBlog.Backend.Push.Options;
using snowcoreBlog.PublicApi.Utilities.DataResult;

namespace snowcoreBlog.Backend.Push.Features.Ntfy;

public class SendPushUsingNtfyConsumer(IValidator<SendGenericPush> validator,
                                       INotificator notificator,
                                       IOptions<NtfyOptions> ntfyOptions) : IConsumer<SendGenericPush>
{
    public async Task Consume(ConsumeContext<SendGenericPush> context)
    {
        var sendMessage = context.Message;
        var result = await validator.ValidateAsync(sendMessage, context.CancellationToken);
        if (!result.IsValid)
        {
            await context.RespondAsync(
                new DataResult<GenericPushSent>(
                    Errors: result.Errors.Select(e => new NoneDetail(e.PropertyName, e.ErrorMessage)).ToList()));
            return;
        }

        var message = new NtfyMessageBuilder(sendMessage.Topic)
            .WithTitle(sendMessage.Subject)
            .WithPriority(sendMessage.Priority.ToNtfyPriority());

        if (!string.IsNullOrWhiteSpace(sendMessage.Content))
            message = message.WithBody(sendMessage.Content, sendMessage.IsContentMarkdown);

        if (!string.IsNullOrWhiteSpace(sendMessage.Email))
            message = message.WithEmail(sendMessage.Email);

        if (!string.IsNullOrWhiteSpace(sendMessage.PhoneNumber))
            message = message.WithPhoneNumber(sendMessage.PhoneNumber);

        if (!string.IsNullOrWhiteSpace(sendMessage.IconUri))
            message = message.WithIconUri(sendMessage.IconUri);

        if (!string.IsNullOrWhiteSpace(sendMessage.ClickUri))
            message = message.WithClickUri(sendMessage.ClickUri);

        if (sendMessage.Tags.Count > 0)
            message = message.WithTags(sendMessage.Tags);

        if (sendMessage.Attachment is not default(NotificationAttachment))
            message = message.WithAttachment(sendMessage.Attachment.Uri, sendMessage.Attachment.Name);

        if (sendMessage.Actions.Count > 0)
            message = message.WithActions(sendMessage.Actions.Select(x => x.ToNtfyAction()).ToArray());

        // Token-authenticated delivery (ntfy.sh protected topics / rate limits).
        var notificatorClient = string.IsNullOrWhiteSpace(ntfyOptions.Value.AccessToken)
            ? notificator
            : notificator.WithAccessToken(ntfyOptions.Value.AccessToken);

        var notifyTask = notificatorClient.NotifyAsync(message.Build(), context.CancellationToken);
        var responseTask = context.Publish<GenericPushSent>(new(), context.CancellationToken);

        await Task.WhenAll(notifyTask, responseTask);
    }
}