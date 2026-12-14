using LinkSpace.Api.Conversations;
using LinkSpace.Api.Data.Entities;
using static LinkSpace.Api.Channels.ChannelConstants;

namespace LinkSpace.Api.Channels;

public sealed class ChannelService(IChannelRepository repository) : IChannelService
{
    public async Task<ChannelResponse> CreateChannelAsync(
        long currentUserId, CreateChannelRequest request, CancellationToken cancellationToken)
    {
        // BR-5: uniqueness ignores letter case and leading/trailing spaces.
        var name = request.Name.Trim();
        var normalizedName = name.ToLowerInvariant();
        if (await repository.ChannelNameExistsAsync(normalizedName, cancellationToken))
        {
            throw new ChannelNameTakenException();
        }

        var channel = new Channel
        {
            Name = name,
            NormalizedName = normalizedName,
            Description = string.IsNullOrWhiteSpace(request.Description) ? null : request.Description.Trim()
        };
        // FR-3.1: the creator automatically becomes the owner and the first member.
        var created = await repository.AddChannelWithOwnerAsync(channel, currentUserId, cancellationToken);
        return new ChannelResponse(
            created.Id, created.Name, created.Description, MemberCount: 1, IsMember: true, created.CreatedAt);
    }

    public async Task<ChannelPageResponse> ListChannelsAsync(
        long currentUserId, long? afterChannelId, int pageSize, CancellationToken cancellationToken)
    {
        // One extra row is read only to know whether another page exists.
        var channels = await repository.ListChannelsAsync(
            currentUserId, afterChannelId, pageSize + 1, cancellationToken);
        if (channels.Count <= pageSize)
        {
            return new ChannelPageResponse(channels, NextCursor: null);
        }

        var page = channels.Take(pageSize).ToList();
        return new ChannelPageResponse(page, page[^1].Id.ToString());
    }

    public async Task<ChannelResponse> GetChannelAsync(
        long currentUserId, long channelId, CancellationToken cancellationToken) =>
        await repository.FindChannelAsync(channelId, currentUserId, cancellationToken)
            ?? throw new ChannelNotFoundException(Messages.ChannelNotFound);

    public async Task<ChannelMemberResponse> JoinChannelAsync(
        long currentUserId, long channelId, CancellationToken cancellationToken)
    {
        await EnsureChannelExistsAsync(channelId, cancellationToken);
        var result = await AddMemberIfMissingAsync(channelId, currentUserId, cancellationToken);
        return result.Member;
    }

    public async Task LeaveChannelAsync(long currentUserId, long channelId, CancellationToken cancellationToken)
    {
        await EnsureChannelExistsAsync(channelId, cancellationToken);

        var member = await repository.FindMemberAsync(channelId, currentUserId, cancellationToken)
            ?? throw new ChannelNotFoundException(Messages.NotAMember);

        // BR-6 / BR-13: a channel must always have an owner, so the owner must transfer ownership first.
        if (member.Role == ChannelMemberRole.Owner)
        {
            throw new OwnerMustTransferException();
        }

        await RemoveRegularMemberAsync(channelId, currentUserId, Messages.NotAMember, cancellationToken);
    }

    public async Task<IReadOnlyList<ChannelMemberResponse>> ListMembersAsync(
        long currentUserId, long channelId, CancellationToken cancellationToken)
    {
        await EnsureChannelExistsAsync(channelId, cancellationToken);

        // FR-3.2: only channel members can see what happens inside the channel.
        if (await repository.FindMemberAsync(channelId, currentUserId, cancellationToken) is null)
        {
            throw new NotAChannelMemberException();
        }

        var members = await repository.ListMembersAsync(channelId, cancellationToken);
        return members.Select(ToResponse).ToList();
    }

    public async Task<ChannelMembershipResult> AddMemberAsync(
        long currentUserId, long channelId, long userId, CancellationToken cancellationToken)
    {
        await EnsureChannelExistsAsync(channelId, cancellationToken);
        await EnsureIsOwnerAsync(channelId, currentUserId, Messages.OnlyOwnerCanManageMembers, cancellationToken);

        if (!await repository.UserExistsAsync(userId, cancellationToken))
        {
            throw new ChannelNotFoundException(Messages.UserNotFound);
        }

        // FR-3.4: the user becomes a member immediately, no confirmation is needed.
        return await AddMemberIfMissingAsync(channelId, userId, cancellationToken);
    }

    public async Task RemoveMemberAsync(
        long currentUserId, long channelId, long userId, CancellationToken cancellationToken)
    {
        await EnsureChannelExistsAsync(channelId, cancellationToken);
        await EnsureIsOwnerAsync(channelId, currentUserId, Messages.OnlyOwnerCanManageMembers, cancellationToken);

        // BR-6 / BR-13: the owner cannot remove themselves, the channel would be left without an owner.
        if (userId == currentUserId)
        {
            throw new OwnerMustTransferException();
        }

        if (await repository.FindMemberAsync(channelId, userId, cancellationToken) is null)
        {
            throw new ChannelNotFoundException(Messages.MemberNotFound);
        }

        await RemoveRegularMemberAsync(channelId, userId, Messages.MemberNotFound, cancellationToken);
    }

    /// <summary>
    /// Removes a regular member. The role may change between our check and the delete
    /// (a parallel ownership transfer), so if nothing was deleted we find out why.
    /// </summary>
    private async Task RemoveRegularMemberAsync(
        long channelId, long userId, string notFoundMessage, CancellationToken cancellationToken)
    {
        if (await repository.RemoveMemberAsync(channelId, userId, cancellationToken))
        {
            return;
        }

        var member = await repository.FindMemberAsync(channelId, userId, cancellationToken);
        if (member?.Role == ChannelMemberRole.Owner)
        {
            // BR-6 / BR-13: the user has just become the owner, so they cannot be removed.
            throw new OwnerMustTransferException();
        }

        throw new ChannelNotFoundException(notFoundMessage);
    }

    public async Task<ChannelMemberResponse> TransferOwnershipAsync(
        long currentUserId, long channelId, long newOwnerId, CancellationToken cancellationToken)
    {
        await EnsureChannelExistsAsync(channelId, cancellationToken);
        await EnsureIsOwnerAsync(channelId, currentUserId, Messages.OnlyOwnerCanTransfer, cancellationToken);

        if (newOwnerId == currentUserId)
        {
            throw new ChannelValidationException(Fields.UserId, Messages.AlreadyOwner);
        }

        // FR-3.6: ownership can be given only to an existing member of the channel.
        if (await repository.FindMemberAsync(channelId, newOwnerId, cancellationToken) is null)
        {
            throw new ChannelValidationException(Fields.UserId, Messages.NewOwnerMustBeMember);
        }

        if (!await repository.TransferOwnershipAsync(channelId, currentUserId, newOwnerId, cancellationToken))
        {
            // The roles changed between the checks above and the update, so we check again why.
            await ThrowTransferFailureAsync(channelId, currentUserId, cancellationToken);
        }

        var newOwner = await repository.FindMemberAsync(channelId, newOwnerId, cancellationToken)
            ?? throw new InvalidOperationException();
        return ToResponse(newOwner);
    }

    /// <summary>
    /// Explains a failed transfer: either a parallel transfer already made someone else
    /// the owner (403), or the new owner left the channel in the meantime (400).
    /// </summary>
    private async Task ThrowTransferFailureAsync(long channelId, long currentUserId, CancellationToken cancellationToken)
    {
        await EnsureIsOwnerAsync(channelId, currentUserId, Messages.OnlyOwnerCanTransfer, cancellationToken);
        throw new ChannelValidationException(Fields.UserId, Messages.NewOwnerMustBeMember);
    }

    /// <summary>BR-14: adding an existing member changes nothing and returns the existing membership.</summary>
    private async Task<ChannelMembershipResult> AddMemberIfMissingAsync(
        long channelId, long userId, CancellationToken cancellationToken)
    {
        var existing = await repository.FindMemberAsync(channelId, userId, cancellationToken);
        if (existing is not null)
        {
            return new ChannelMembershipResult(ToResponse(existing), WasCreated: false);
        }

        var wasCreated = true;
        try
        {
            await repository.AddMemberAsync(channelId, userId, cancellationToken);
        }
        catch (ChannelMemberAlreadyExistsException)
        {
            // Another request added the same member at the same moment; the membership exists now.
            wasCreated = false;
        }

        var member = await repository.FindMemberAsync(channelId, userId, cancellationToken)
            ?? throw new InvalidOperationException();
        return new ChannelMembershipResult(ToResponse(member), wasCreated);
    }

    private async Task EnsureIsOwnerAsync(
        long channelId, long userId, string errorMessage, CancellationToken cancellationToken)
    {
        var member = await repository.FindMemberAsync(channelId, userId, cancellationToken);
        if (member?.Role != ChannelMemberRole.Owner)
        {
            throw new NotChannelOwnerException(errorMessage);
        }
    }

    private async Task EnsureChannelExistsAsync(long channelId, CancellationToken cancellationToken)
    {
        if (!await repository.ChannelExistsAsync(channelId, cancellationToken))
        {
            throw new ChannelNotFoundException(Messages.ChannelNotFound);
        }
    }

    private static ChannelMemberResponse ToResponse(ChannelMember member) =>
        new(new PublicUserResponse(member.User.Id, member.User.DisplayName),
            member.Role == ChannelMemberRole.Owner ? Roles.Owner : Roles.Member,
            member.JoinedAt);
}
