namespace LinkSpace.Api.Accounts;

/// <summary>The only entry point to the database for account deletion.</summary>
public interface IAccountRepository
{
    Task<bool> IsActiveUserAsync(long userId, CancellationToken cancellationToken);

    Task<IReadOnlyList<OwnedChannel>> ListOwnedChannelsAsync(long userId, CancellationToken cancellationToken);

    /// <summary>Carries out the whole plan in one transaction.</summary>
    /// <returns>False (and nothing saved) if channels or the user changed after the plan was made.</returns>
    Task<bool> TryDeleteAccountAsync(AccountDeletionPlan plan, CancellationToken cancellationToken);
}
