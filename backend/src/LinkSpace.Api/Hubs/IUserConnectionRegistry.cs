namespace LinkSpace.Api.Hubs;

public interface IUserConnectionRegistry
{
    bool TryRegister(long userId, string connectionId, Action abort);
    void Remove(string connectionId);
    void RevokeUser(long userId);
}
