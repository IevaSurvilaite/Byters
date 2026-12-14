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

/// <summary>Request body for adding a member (openapi: AddChannelMemberRequest).</summary>
public sealed record AddChannelMemberRequest
{
    [JsonPropertyName(Fields.UserId)]
    public long UserId { get; init; }
}

/// <summary>Request body for transferring ownership (openapi: TransferOwnershipRequest).</summary>
public sealed record TransferOwnershipRequest
{
    [JsonPropertyName(Fields.UserId)]
    public long UserId { get; init; }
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

/// <summary>Service result: the membership and whether it was just created (201) or already existed (200).</summary>
public sealed record ChannelMembershipResult(ChannelMemberResponse Member, bool WasCreated);
