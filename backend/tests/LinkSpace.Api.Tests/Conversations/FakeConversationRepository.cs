using LinkSpace.Api.Conversations;
using LinkSpace.Api.Data.Entities;

namespace LinkSpace.Api.Tests.Conversations;

/// <summary>In-memory repository stub, so the service rules can be tested without a database.</summary>
public sealed class FakeConversationRepository : IConversationRepository
{
    public Dictionary<long, User> Users { get; } = [];
    public List<PrivateConversation> Conversations { get; } = [];
    public List<DirectConversationRow> DirectRows { get; } = [];
    public List<ChannelConversationRow> ChannelRows { get; } = [];
    public Dictionary<long, Message> Messages { get; } = [];

    /// <summary>Users the search returns (the real filtering is done by the database query).</summary>
    public List<PublicUserResponse> SearchResults { get; } = [];
    public long? SearchedForUserId { get; private set; }
    public string? SearchedQuery { get; private set; }
    public int AddCalls { get; private set; }

    /// <summary>
    /// Simulates another request that created the same pair at the same moment:
    /// the row appears, but our insert fails on the unique index.
    /// </summary>
    public bool SimulateParallelCreate { get; set; }

    public void AddUser(long id, string displayName) =>
        Users[id] = new User
        {
            Id = id,
            Email = $"user{id}@example.com",
            NormalizedEmail = $"user{id}@example.com",
            DisplayName = displayName,
            PasswordHash = "hash",
            PasswordSalt = "salt"
        };

    public Task<User?> FindUserAsync(long userId, CancellationToken cancellationToken) =>
        Task.FromResult(Users.GetValueOrDefault(userId));

    public Task<IReadOnlyList<PublicUserResponse>> SearchUsersAsync(
        long currentUserId, string query, long? afterUserId, int count, CancellationToken cancellationToken)
    {
        SearchedForUserId = currentUserId;
        SearchedQuery = query;
        return Task.FromResult<IReadOnlyList<PublicUserResponse>>(SearchResults
            .Where(user => afterUserId == null || user.Id > afterUserId)
            .OrderBy(user => user.Id)
            .Take(count)
            .ToList());
    }

    public Task<PrivateConversation?> FindDirectConversationAsync(
        long user1Id, long user2Id, CancellationToken cancellationToken) =>
        Task.FromResult(Conversations.SingleOrDefault(conversation =>
            conversation.User1Id == user1Id && conversation.User2Id == user2Id));

    public Task<IReadOnlyList<DirectConversationRow>> ListDirectConversationsAsync(
        long userId, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<DirectConversationRow>>(DirectRows);

    public Task<IReadOnlyList<ChannelConversationRow>> ListChannelConversationsAsync(
        long userId, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<ChannelConversationRow>>(ChannelRows);

    public Task<IReadOnlyList<Message>> FindMessagesAsync(
        IReadOnlyCollection<long> messageIds, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<Message>>(messageIds
            .Where(Messages.ContainsKey)
            .Select(id => Messages[id])
            .ToList());

    public Task<PrivateConversation> AddDirectConversationAsync(
        long user1Id, long user2Id, CancellationToken cancellationToken)
    {
        AddCalls++;
        var conversation = new PrivateConversation
        {
            Id = Conversations.Count + 1,
            User1Id = user1Id,
            User2Id = user2Id
        };
        Conversations.Add(conversation);
        if (SimulateParallelCreate)
        {
            throw new DirectConversationAlreadyExistsException();
        }

        return Task.FromResult(conversation);
    }
}
