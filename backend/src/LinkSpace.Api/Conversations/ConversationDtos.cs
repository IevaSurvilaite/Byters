using System.Text.Json.Serialization;
using LinkSpace.Api.Messaging;
using static LinkSpace.Api.Conversations.ConversationConstants;

namespace LinkSpace.Api.Conversations;

/// <summary>Request body for starting a direct conversation (openapi: CreateDirectConversationRequest).</summary>
public sealed record CreateDirectConversationRequest
{
    [JsonPropertyName(JsonFields.UserId)]
    public long UserId { get; init; }
}

/// <summary>Public data about another user; email is never returned (openapi: PublicUser).</summary>
public sealed record PublicUserResponse(
    long Id,
    [property: JsonPropertyName(JsonFields.DisplayName)] string DisplayName);

/// <summary>One page of user search results (openapi: UserPage). Emails are never returned.</summary>
public sealed record UserPageResponse(
    IReadOnlyList<PublicUserResponse> Items,
    [property: JsonPropertyName(JsonFields.NextCursor)] string? NextCursor);

/// <summary>A direct conversation as seen by the current user (openapi: DirectConversation).</summary>
public sealed record DirectConversationResponse(
    long Id,
    PublicUserResponse Participant,
    [property: JsonPropertyName(JsonFields.CreatedAt)] DateTimeOffset CreatedAt)
{
    public string Type => DirectConversationType;

    /// <summary>FR-2.4: the newest message, in the same format as the messages API; null if there are none.</summary>
    [JsonPropertyName(JsonFields.LastMessage)]
    public MessageResponse? LastMessage { get; init; }
}

/// <summary>A channel the current user is a member of, as a conversation list item (openapi: ChannelConversation).</summary>
public sealed record ChannelConversationResponse(
    [property: JsonPropertyName(JsonFields.ChannelId)] long ChannelId,
    string Title,
    [property: JsonPropertyName(JsonFields.CreatedAt)] DateTimeOffset CreatedAt)
{
    public string Type => ChannelConversationType;

    /// <summary>FR-2.4: the newest message, in the same format as the messages API; null if there are none.</summary>
    [JsonPropertyName(JsonFields.LastMessage)]
    public MessageResponse? LastMessage { get; init; }
}

/// <summary>
/// One page of the conversation list (openapi: ConversationPage). Items are either
/// DirectConversationResponse or ChannelConversationResponse, told apart by "type".
/// </summary>
public sealed record ConversationPageResponse(
    IReadOnlyList<object> Items,
    [property: JsonPropertyName(JsonFields.NextCursor)] string? NextCursor);

/// <summary>Data read from the database for one direct conversation in the list.</summary>
public sealed record DirectConversationRow(
    long Id,
    long OtherUserId,
    string OtherUserDisplayName,
    DateTimeOffset CreatedAt,
    DateTimeOffset? LastMessageAt,
    long? LastMessageId = null);

/// <summary>Data read from the database for one channel in the list.</summary>
public sealed record ChannelConversationRow(
    long ChannelId,
    string Name,
    DateTimeOffset CreatedAt,
    DateTimeOffset? LastMessageAt,
    long? LastMessageId = null);

/// <summary>Service result: the conversation and whether it was just created (201) or already existed (200).</summary>
public sealed record DirectConversationResult(DirectConversationResponse Conversation, bool WasCreated);
