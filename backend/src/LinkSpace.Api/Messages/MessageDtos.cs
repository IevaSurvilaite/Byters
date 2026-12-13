using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using LinkSpace.Api.Conversations;
using LinkSpace.Api.Data.Entities;

namespace LinkSpace.Api.Messaging;

public sealed record EditMessageRequest
{
    [JsonPropertyName(MessageConstants.Fields.Content)]
    public string? Content { get; init; }
}

public sealed record SendMessageForm
{
    [Required]
    [JsonPropertyName(MessageConstants.Fields.ClientMessageId)]
    public Guid? ClientMessageId { get; init; }

    [JsonPropertyName(MessageConstants.Fields.Content)]
    public string? Content { get; init; }

    [JsonPropertyName(MessageConstants.Fields.File)]
    public IFormFile? File { get; init; }
}

public sealed record MessageResponse(
    long Id,
    PublicUserResponse Sender,
    [property: JsonPropertyName("conversation_id")] long? ConversationId,
    [property: JsonPropertyName("channel_id")] long? ChannelId,
    [property: JsonPropertyName(MessageConstants.Fields.ClientMessageId)] Guid ClientMessageId,
    [property: JsonPropertyName(MessageConstants.Fields.SequenceNumber)] long SequenceNumber,
    string? Content,
    [property: JsonPropertyName(MessageConstants.Fields.IsEdited)] bool IsEdited,
    [property: JsonPropertyName(MessageConstants.Fields.IsDeleted)] bool IsDeleted,
    [property: JsonPropertyName(MessageConstants.Fields.CreatedAt)] DateTimeOffset CreatedAt,
    [property: JsonPropertyName(MessageConstants.Fields.EditedAt)] DateTimeOffset? EditedAt,
    [property: JsonPropertyName(MessageConstants.Fields.DeletedAt)] DateTimeOffset? DeletedAt)
{
    public static MessageResponse From(Message message) =>
        new(
            message.Id,
            new PublicUserResponse(message.Sender.Id, message.Sender.DisplayName),
            message.PrivateConversationId,
            message.ChannelId,
            message.ClientMessageId,
            message.SequenceNo,
            message.Content,
            message.EditedAt is not null,
            message.DeletedAt is not null,
            message.CreatedAt,
            message.EditedAt,
            message.DeletedAt);
}

public sealed record MessagePageResponse(
    IReadOnlyList<MessageResponse> Items,
    [property: JsonPropertyName("has_older")] bool HasOlder,
    [property: JsonPropertyName("next_before_seq")] long? NextBeforeSequence,
    [property: JsonPropertyName("has_newer")] bool HasNewer,
    [property: JsonPropertyName("next_after_seq")] long? NextAfterSequence);

public readonly record struct MessageTarget(long? ConversationId, long? ChannelId)
{
    public static MessageTarget Direct(long conversationId) => new(conversationId, null);
    public static MessageTarget Channel(long channelId) => new(null, channelId);

    public long Id => ConversationId ?? ChannelId ?? 0;

    public bool Matches(Message message) =>
        message.PrivateConversationId == ConversationId && message.ChannelId == ChannelId;
}

public enum MessageTargetAccess
{
    Allowed,
    NotFound,
    Forbidden
}

public sealed record MessageWriteResult(Message Message, bool WasCreated);

public sealed record MessageMutationResult(
    MessageResponse Message,
    IReadOnlyList<long> RecipientIds,
    bool WasChanged);
