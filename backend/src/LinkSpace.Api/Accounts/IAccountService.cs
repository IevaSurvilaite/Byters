namespace LinkSpace.Api.Accounts;

/// <summary>Deleting the signed-in user's account.</summary>
public interface IAccountService
{
    /// <summary>Deletes all personal data of the user; does nothing if the account is already deleted.</summary>
    Task DeleteAccountAsync(long userId, CancellationToken cancellationToken);
}
