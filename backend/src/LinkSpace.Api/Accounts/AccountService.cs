using LinkSpace.Api.Hubs;
using static LinkSpace.Api.Accounts.AccountConstants;

namespace LinkSpace.Api.Accounts;

public sealed class AccountService(
    IAccountRepository repository,
    IUserConnectionRegistry connections) : IAccountService
{
    public async Task DeleteAccountAsync(long userId, CancellationToken cancellationToken)
    {
        // Channels can change while we plan (someone joins or leaves), so the plan is made again
        // if the database no longer matches it. Nothing is saved from a failed attempt.
        for (var attempt = 1; attempt <= MaxDeletionAttempts; attempt++)
        {
            if (!await repository.IsActiveUserAsync(userId, cancellationToken))
            {
                connections.RevokeUser(userId);
                return;
            }

            var ownedChannels = await repository.ListOwnedChannelsAsync(userId, cancellationToken);
            var plan = BuildPlan(userId, ownedChannels);
            if (await repository.TryDeleteAccountAsync(plan, cancellationToken))
            {
                connections.RevokeUser(userId);
                return;
            }
        }

        throw new InvalidOperationException(DeletionFailed);
    }

    /// <summary>
    /// BR-6: a channel must always have an owner, so ownership goes to the member who joined first.
    /// A channel with no other members is deleted together with the account.
    /// </summary>
    private static AccountDeletionPlan BuildPlan(long userId, IReadOnlyList<OwnedChannel> ownedChannels)
    {
        var handOvers = ownedChannels
            .Where(channel => channel.OtherMembers.Count > 0)
            .Select(channel => new OwnershipHandOver(channel.ChannelId, OldestMember(channel)))
            .ToList();
        var channelsToDelete = ownedChannels
            .Where(channel => channel.OtherMembers.Count == 0)
            .Select(channel => channel.ChannelId)
            .ToList();
        return new AccountDeletionPlan(userId, handOvers, channelsToDelete, DateTimeOffset.UtcNow);
    }

    private static long OldestMember(OwnedChannel channel) =>
        channel.OtherMembers
            .OrderBy(member => member.JoinedAt)
            .ThenBy(member => member.UserId)
            .First()
            .UserId;
}
