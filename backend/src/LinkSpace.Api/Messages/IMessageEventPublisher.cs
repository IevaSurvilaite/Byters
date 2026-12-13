namespace LinkSpace.Api.Messaging;

public interface IMessageEventPublisher
{
    Task MessageCreatedAsync(
        MessageResponse message, IReadOnlyList<long> recipientIds, CancellationToken cancellationToken);

    Task MessageUpdatedAsync(
        MessageResponse message, IReadOnlyList<long> recipientIds, CancellationToken cancellationToken);

    Task MessageDeletedAsync(
        MessageResponse message, IReadOnlyList<long> recipientIds, CancellationToken cancellationToken);
}
