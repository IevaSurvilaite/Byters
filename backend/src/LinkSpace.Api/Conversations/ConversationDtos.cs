using System.Text.Json.Serialization;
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

/// <summary>A direct conversation as seen by the current user (openapi: DirectConversation).</summary>
public sealed record DirectConversationResponse(
    long Id,
    PublicUserResponse Participant,
    [property: JsonPropertyName(JsonFields.CreatedAt)] DateTimeOffset CreatedAt)
{
    public string Type => DirectConversationType;

    // Messages are implemented by another module; until then there is no last message.
    [JsonPropertyName(JsonFields.LastMessage)]
    public object? LastMessage => null;
}

/// <summary>Service result: the conversation and whether it was just created (201) or already existed (200).</summary>
public sealed record DirectConversationResult(DirectConversationResponse Conversation, bool WasCreated);
