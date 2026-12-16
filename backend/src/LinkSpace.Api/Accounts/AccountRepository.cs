using LinkSpace.Api.Data;
using LinkSpace.Api.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using static LinkSpace.Api.Accounts.AccountConstants;

namespace LinkSpace.Api.Accounts;

public sealed class AccountRepository(AppDbContext db) : IAccountRepository
{
    public Task<bool> IsActiveUserAsync(long userId, CancellationToken cancellationToken) =>
        db.Users.AnyAsync(user => user.Id == userId && user.DeletedAt == null, cancellationToken);

    public async Task<IReadOnlyList<OwnedChannel>> ListOwnedChannelsAsync(
        long userId, CancellationToken cancellationToken)
    {
        var channelIds = await db.ChannelMembers.AsNoTracking()
            .Where(member => member.UserId == userId && member.Role == ChannelMemberRole.Owner)
            .Select(member => member.ChannelId)
            .ToListAsync(cancellationToken);

        var otherMembers = await db.ChannelMembers.AsNoTracking()
            .Where(member => channelIds.Contains(member.ChannelId) && member.UserId != userId)
            .Select(member => new { member.ChannelId, member.UserId, member.JoinedAt })
            .ToListAsync(cancellationToken);

        return channelIds
            .Select(channelId => new OwnedChannel(
                channelId,
                otherMembers
                    .Where(member => member.ChannelId == channelId)
                    .Select(member => new ChannelMemberInfo(member.UserId, member.JoinedAt))
                    .ToList()))
            .ToList();
    }

    public async Task<bool> TryDeleteAccountAsync(AccountDeletionPlan plan, CancellationToken cancellationToken)
    {
        // Everything happens in one transaction: either the whole account is deleted or nothing changes.
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);

        try
        {
            var changed = !await DeleteEmptyChannelsAsync(plan, cancellationToken)
                || !await RemoveMembershipsAsync(plan, cancellationToken)
                || !await HandOverOwnershipAsync(plan, cancellationToken);
            if (changed)
            {
                await transaction.RollbackAsync(cancellationToken);
                return false;
            }

            await DeleteMessageContentAsync(plan, cancellationToken);
            await DeleteSessionsAsync(plan.UserId, cancellationToken);
            if (!await AnonymizeUserAsync(plan, cancellationToken))
            {
                await transaction.RollbackAsync(cancellationToken);
                return false;
            }

            await transaction.CommitAsync(cancellationToken);
            return true;
        }
        catch (Exception exception) when (IsOwnerUniquenessViolation(exception))
        {
            await transaction.RollbackAsync(CancellationToken.None);
            return false;
        }
    }

    /// <summary>Deletes owned channels that have no other members (their messages go with them).</summary>
    private async Task<bool> DeleteEmptyChannelsAsync(AccountDeletionPlan plan, CancellationToken cancellationToken)
    {
        foreach (var channelId in plan.ChannelsToDelete)
        {
            // Not deleted if someone joined in the meantime.
            var deleted = await db.Channels
                .Where(channel => channel.Id == channelId
                    && !channel.Members.Any(member => member.UserId != plan.UserId))
                .ExecuteDeleteAsync(cancellationToken);
            if (deleted != 1)
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Removes the user from all channels; fails if they own a channel the plan did not expect.</summary>
    private async Task<bool> RemoveMembershipsAsync(AccountDeletionPlan plan, CancellationToken cancellationToken)
    {
        var ownedChannels = await db.ChannelMembers
            .CountAsync(member => member.UserId == plan.UserId && member.Role == ChannelMemberRole.Owner,
                cancellationToken);
        if (ownedChannels != plan.HandOvers.Count)
        {
            return false;
        }

        await db.ChannelMembers
            .Where(member => member.UserId == plan.UserId)
            .ExecuteDeleteAsync(cancellationToken);
        return true;
    }

    /// <summary>BR-6: every remaining channel gets exactly one new owner.</summary>
    private async Task<bool> HandOverOwnershipAsync(AccountDeletionPlan plan, CancellationToken cancellationToken)
    {
        foreach (var handOver in plan.HandOvers)
        {
            // Not promoted if the chosen member left in the meantime.
            var promoted = await db.ChannelMembers
                .Where(member => member.ChannelId == handOver.ChannelId
                    && member.UserId == handOver.NewOwnerId
                    && member.Role == ChannelMemberRole.Member)
                .ExecuteUpdateAsync(
                    setters => setters.SetProperty(member => member.Role, ChannelMemberRole.Owner),
                    cancellationToken);
            if (promoted != 1)
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>BR-10: the user's messages keep their place, but their text is removed.</summary>
    private Task<int> DeleteMessageContentAsync(AccountDeletionPlan plan, CancellationToken cancellationToken) =>
        db.Messages
            .Where(message => message.SenderId == plan.UserId && message.DeletedAt == null)
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(message => message.Content, (string?)null)
                    .SetProperty(message => message.DeletedAt, plan.DeletedAt),
                cancellationToken);

    /// <summary>Signs the user out everywhere and removes unused verification links.</summary>
    private async Task DeleteSessionsAsync(long userId, CancellationToken cancellationToken)
    {
        await db.AuthenticationSessions
            .Where(session => session.UserId == userId)
            .ExecuteDeleteAsync(cancellationToken);
        await db.EmailVerificationTokens
            .Where(token => token.UserId == userId)
            .ExecuteDeleteAsync(cancellationToken);
    }

    /// <summary>
    /// Removes all personal data. The row itself stays only because other people's
    /// conversations and messages point to it; anonymized data is no longer personal data.
    /// </summary>
    private async Task<bool> AnonymizeUserAsync(AccountDeletionPlan plan, CancellationToken cancellationToken)
    {
        var email = $"{DeletedEmailPrefix}{plan.UserId}{DeletedEmailDomain}";
        var anonymized = await db.Users
            .Where(user => user.Id == plan.UserId && user.DeletedAt == null)
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(user => user.DisplayName, DeletedDisplayName)
                    .SetProperty(user => user.Email, email)
                    .SetProperty(user => user.NormalizedEmail, email.ToUpperInvariant())
                    .SetProperty(user => user.PasswordHash, string.Empty)
                    .SetProperty(user => user.PasswordSalt, string.Empty)
                    .SetProperty(user => user.DeletedAt, plan.DeletedAt),
                cancellationToken);
        return anonymized == 1;
    }

    private static bool IsOwnerUniquenessViolation(Exception exception) =>
        exception switch
        {
            PostgresException
            {
                SqlState: PostgresErrorCodes.UniqueViolation,
                ConstraintName: OwnerChannelUniqueIndex
            } => true,
            DbUpdateException
            {
                InnerException: PostgresException
                {
                    SqlState: PostgresErrorCodes.UniqueViolation,
                    ConstraintName: OwnerChannelUniqueIndex
                }
            } => true,
            _ => false
        };
}
