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

        // BR-14: joining again changes nothing and returns the existing membership.
        var member = await repository.FindMemberAsync(channelId, currentUserId, cancellationToken);
        if (member is null)
        {
            try
            {
                await repository.AddMemberAsync(channelId, currentUserId, cancellationToken);
            }
            catch (ChannelMemberAlreadyExistsException)
            {
                // The same user joined from another device at the same moment; the membership exists now.
            }

            member = await repository.FindMemberAsync(channelId, currentUserId, cancellationToken)
                ?? throw new InvalidOperationException();
        }

        return ToResponse(member);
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

        await repository.RemoveMemberAsync(channelId, currentUserId, cancellationToken);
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
