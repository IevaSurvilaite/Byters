using System.Text.Json.Serialization;
using LinkSpace.Api.Conversations;
using static LinkSpace.Api.Channels.ChannelConstants;

namespace LinkSpace.Api.Channels;

/// <summary>Request body for creating a channel (openapi: CreateChannelRequest).</summary>
public sealed record CreateChannelRequest
{
    public string Name { get; init; } = string.Empty;
    public string? Description { get; init; }
}

/// <summary>A channel as seen by the current user (openapi: Channel).</summary>
public sealed record ChannelResponse(
    long Id,
    string Name,
    string? Description,
    [property: JsonPropertyName(Fields.MemberCount)] int MemberCount,
    [property: JsonPropertyName(Fields.IsMember)] bool IsMember,
    [property: JsonPropertyName(Fields.CreatedAt)] DateTimeOffset CreatedAt);

/// <summary>One page of the channel catalog (openapi: ChannelPage).</summary>
public sealed record ChannelPageResponse(
    IReadOnlyList<ChannelResponse> Items,
    [property: JsonPropertyName(Fields.NextCursor)] string? NextCursor);

/// <summary>A channel membership (openapi: ChannelMember).</summary>
public sealed record ChannelMemberResponse(
    PublicUserResponse User,
    string Role,
    [property: JsonPropertyName(Fields.JoinedAt)] DateTimeOffset JoinedAt);
