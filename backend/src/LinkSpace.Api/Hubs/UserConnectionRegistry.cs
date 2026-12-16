using System.Collections.Concurrent;

namespace LinkSpace.Api.Hubs;

public sealed class UserConnectionRegistry : IUserConnectionRegistry
{
    private readonly ConcurrentDictionary<string, UserConnection> _connections = new();
    private readonly ConcurrentDictionary<long, byte> _revokedUsers = new();

    public bool TryRegister(long userId, string connectionId, Action abort)
    {
        if (_revokedUsers.ContainsKey(userId))
        {
            return false;
        }

        if (!_connections.TryAdd(connectionId, new UserConnection(userId, abort)))
        {
            return false;
        }

        if (!_revokedUsers.ContainsKey(userId))
        {
            return true;
        }

        if (_connections.TryRemove(connectionId, out var connection))
        {
            connection.Abort();
        }

        return false;
    }

    public void Remove(string connectionId) => _connections.TryRemove(connectionId, out _);

    public void RevokeUser(long userId)
    {
        _revokedUsers.TryAdd(userId, 0);
        foreach (var (connectionId, connection) in _connections)
        {
            if (connection.UserId == userId &&
                _connections.TryRemove(connectionId, out var removed))
            {
                removed.Abort();
            }
        }
    }

    private sealed record UserConnection(long UserId, Action Abort);
}
