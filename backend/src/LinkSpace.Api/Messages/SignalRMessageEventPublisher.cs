using LinkSpace.Api.Hubs;
using Microsoft.AspNetCore.SignalR;

namespace LinkSpace.Api.Messaging;

public sealed class SignalRMessageEventPublisher(IHubContext<ChatHub> hubContext)
    : IMessageEventPublisher
{
    public Task MessageCreatedAsync(
        MessageResponse message, IReadOnlyList<long> recipientIds, CancellationToken cancellationToken) =>
        PublishAsync(MessageConstants.Events.Created, message, recipientIds, cancellationToken);

    public Task MessageUpdatedAsync(
        MessageResponse message, IReadOnlyList<long> recipientIds, CancellationToken cancellationToken) =>
        PublishAsync(MessageConstants.Events.Updated, message, recipientIds, cancellationToken);

    public Task MessageDeletedAsync(
        MessageResponse message, IReadOnlyList<long> recipientIds, CancellationToken cancellationToken) =>
        PublishAsync(MessageConstants.Events.Deleted, message, recipientIds, cancellationToken);

    private Task PublishAsync(
        string eventName,
        MessageResponse message,
        IReadOnlyList<long> recipientIds,
        CancellationToken cancellationToken) =>
        recipientIds.Count == 0
            ? Task.CompletedTask
            : hubContext.Clients.Users(recipientIds.Select(id => id.ToString()))
                .SendAsync(eventName, message, cancellationToken);
}
