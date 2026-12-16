namespace LinkSpace.Api.Accounts;

/// <summary>Another member of a channel the deleted user owns.</summary>
public sealed record ChannelMemberInfo(long UserId, DateTimeOffset JoinedAt);

/// <summary>A channel the user owns, with all its other members.</summary>
public sealed record OwnedChannel(long ChannelId, IReadOnlyList<ChannelMemberInfo> OtherMembers);

/// <summary>Ownership of a channel goes to another member.</summary>
public sealed record OwnershipHandOver(long ChannelId, long NewOwnerId);

/// <summary>Everything that has to change in the database to delete one account.</summary>
public sealed record AccountDeletionPlan(
    long UserId,
    IReadOnlyList<OwnershipHandOver> HandOvers,
    IReadOnlyList<long> ChannelsToDelete,
    DateTimeOffset DeletedAt);
