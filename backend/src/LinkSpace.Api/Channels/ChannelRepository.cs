using LinkSpace.Api.Data;
using LinkSpace.Api.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace LinkSpace.Api.Channels;

public sealed class ChannelRepository(AppDbContext db) : IChannelRepository
{
    public Task<bool> ChannelExistsAsync(long channelId, CancellationToken cancellationToken) =>
        db.Channels.AnyAsync(channel => channel.Id == channelId, cancellationToken);

    public Task<bool> UserExistsAsync(long userId, CancellationToken cancellationToken) =>
        db.Users.AnyAsync(user => user.Id == userId && user.DeletedAt == null, cancellationToken);

    public Task<bool> ChannelNameExistsAsync(string normalizedName, CancellationToken cancellationToken) =>
        db.Channels.AnyAsync(channel => channel.NormalizedName == normalizedName, cancellationToken);

    public async Task<Channel> AddChannelWithOwnerAsync(
        Channel channel, long ownerId, CancellationToken cancellationToken)
    {
        // Channel and its owner are saved in one SaveChanges call (one transaction),
        // so a channel can never exist without an owner (BR-6).
        channel.Members.Add(new ChannelMember { UserId = ownerId, Role = ChannelMemberRole.Owner });
        db.Channels.Add(channel);
        try
        {
            await db.SaveChangesAsync(cancellationToken);
            return channel;
        }
        catch (DbUpdateException exception) when (IsUniqueViolation(exception))
        {
            // The unique index on NormalizedName rejected a duplicate created at the same moment.
            db.ChangeTracker.Clear();
            throw new ChannelNameTakenException();
        }
    }

    public Task<ChannelResponse?> FindChannelAsync(
        long channelId, long currentUserId, CancellationToken cancellationToken) =>
        db.Channels.AsNoTracking()
            .Where(channel => channel.Id == channelId)
            .Select(channel => new ChannelResponse(
                channel.Id,
                channel.Name,
                channel.Description,
                channel.Members.Count,
                channel.Members.Any(member => member.UserId == currentUserId),
                channel.CreatedAt))
            .SingleOrDefaultAsync(cancellationToken);

    public async Task<IReadOnlyList<ChannelResponse>> ListChannelsAsync(
        long currentUserId, long? afterChannelId, int count, CancellationToken cancellationToken) =>
        await db.Channels.AsNoTracking()
            .Where(channel => afterChannelId == null || channel.Id > afterChannelId)
            .OrderBy(channel => channel.Id)
            .Take(count)
            .Select(channel => new ChannelResponse(
                channel.Id,
                channel.Name,
                channel.Description,
                channel.Members.Count,
                channel.Members.Any(member => member.UserId == currentUserId),
                channel.CreatedAt))
            .ToListAsync(cancellationToken);

    public Task<ChannelMember?> FindMemberAsync(long channelId, long userId, CancellationToken cancellationToken) =>
        db.ChannelMembers.AsNoTracking()
            .Include(member => member.User)
            .SingleOrDefaultAsync(
                member => member.ChannelId == channelId && member.UserId == userId,
                cancellationToken);

    public async Task<IReadOnlyList<ChannelMember>> ListMembersAsync(
        long channelId, CancellationToken cancellationToken) =>
        await db.ChannelMembers.AsNoTracking()
            .Include(member => member.User)
            .Where(member => member.ChannelId == channelId)
            .OrderByDescending(member => member.Role == ChannelMemberRole.Owner)
            .ThenBy(member => member.JoinedAt)
            .ToListAsync(cancellationToken);

    public async Task AddMemberAsync(long channelId, long userId, CancellationToken cancellationToken)
    {
        var member = new ChannelMember { ChannelId = channelId, UserId = userId, Role = ChannelMemberRole.Member };
        db.ChannelMembers.Add(member);
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (IsUniqueViolation(exception))
        {
            // The primary key (ChannelId, UserId) rejected a second row for the same member.
            db.Entry(member).State = EntityState.Detached;
            throw new ChannelMemberAlreadyExistsException();
        }
    }

    public async Task<bool> RemoveMemberAsync(long channelId, long userId, CancellationToken cancellationToken)
    {
        // BR-6: the role is checked in the same DELETE statement. If ownership was transferred
        // to this user after the service checked the role, the owner row is not deleted.
        var removed = await db.ChannelMembers
            .Where(member => member.ChannelId == channelId
                && member.UserId == userId
                && member.Role == ChannelMemberRole.Member)
            .ExecuteDeleteAsync(cancellationToken);
        return removed == 1;
    }

    public async Task<bool> TransferOwnershipAsync(
        long channelId, long currentOwnerId, long newOwnerId, CancellationToken cancellationToken)
    {
        // BR-6: both changes succeed together or neither does, so the channel never
        // ends up without an owner. The old owner is demoted first because the database
        // allows only one owner per channel at any moment.
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);

        var demoted = await db.ChannelMembers
            .Where(member => member.ChannelId == channelId
                && member.UserId == currentOwnerId
                && member.Role == ChannelMemberRole.Owner)
            .ExecuteUpdateAsync(
                setters => setters.SetProperty(member => member.Role, ChannelMemberRole.Member),
                cancellationToken);

        // A parallel request has already changed the owner: stop before promoting anyone,
        // otherwise the database would see two owners and reject the update.
        if (demoted != 1)
        {
            await transaction.RollbackAsync(cancellationToken);
            return false;
        }

        var promoted = await db.ChannelMembers
            .Where(member => member.ChannelId == channelId
                && member.UserId == newOwnerId
                && member.Role == ChannelMemberRole.Member)
            .ExecuteUpdateAsync(
                setters => setters.SetProperty(member => member.Role, ChannelMemberRole.Owner),
                cancellationToken);

        // The new owner left the channel meanwhile: undo the demotion as well.
        if (promoted != 1)
        {
            await transaction.RollbackAsync(cancellationToken);
            return false;
        }

        await transaction.CommitAsync(cancellationToken);
        return true;
    }

    private static bool IsUniqueViolation(DbUpdateException exception) =>
        exception.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation };
}
