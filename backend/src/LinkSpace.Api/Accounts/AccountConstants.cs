namespace LinkSpace.Api.Accounts;

/// <summary>All strings of the account deletion module (lecture rule: no string literals).</summary>
public static class AccountConstants
{
    /// <summary>How many times deletion is planned again if channels changed in the meantime.</summary>
    public const int MaxDeletionAttempts = 3;

    public const string DeletedDisplayName = "Ištrinta paskyra";
    public const string DeletedEmailPrefix = "deleted-";
    public const string DeletedEmailDomain = "@deleted.invalid";
    public const string DeletionFailed = "Account deletion did not succeed after several attempts.";
    public const string OwnerChannelUniqueIndex = "IX_channel_members_ChannelId";

    public static class Routes
    {
        public const string Users = "/api/v1/users";
        public const string Me = "/me";
    }

    public static class OpenApi
    {
        public const string Tag = "Users";
        public const string DeleteName = "DeleteCurrentUser";
        public const string DeleteSummary = "Delete the signed-in user's account";
    }
}
