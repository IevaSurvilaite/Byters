using LinkSpace.Api.Data;
using LinkSpace.Api.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace LinkSpace.Api.Conversations;

public sealed class ConversationRepository(AppDbContext db) : IConversationRepository
{
    public Task<User?> FindUserAsync(long userId, CancellationToken cancellationToken) =>
        db.Users.AsNoTracking()
            .SingleOrDefaultAsync(user => user.Id == userId && user.DeletedAt == null, cancellationToken);

    public async Task<IReadOnlyList<PublicUserResponse>> SearchUsersAsync(
        long currentUserId, string query, long? afterUserId, int count, CancellationToken cancellationToken)
    {
        // Emails are stored upper-cased (NormalizedEmail); names are compared in lower case.
        var nameQuery = query.ToLowerInvariant();
        var emailQuery = query.ToUpperInvariant();
        return await db.Users.AsNoTracking()
            .Where(user => user.Id != currentUserId
                && user.EmailVerifiedAt != null
                && user.DeletedAt == null
                && (afterUserId == null || user.Id > afterUserId)
                && (user.DisplayName.ToLower().Contains(nameQuery) || user.NormalizedEmail.Contains(emailQuery)))
            .OrderBy(user => user.Id)
            .Take(count)
            .Select(user => new PublicUserResponse(user.Id, user.DisplayName))
            .ToListAsync(cancellationToken);
    }

    public Task<PrivateConversation?> FindDirectConversationAsync(
        long user1Id, long user2Id, CancellationToken cancellationToken) =>
        db.PrivateConversations.AsNoTracking()
            .SingleOrDefaultAsync(
                conversation => conversation.User1Id == user1Id && conversation.User2Id == user2Id,
                cancellationToken);

    public async Task<IReadOnlyList<DirectConversationRow>> ListDirectConversationsAsync(
        long userId, CancellationToken cancellationToken) =>
        await db.PrivateConversations.AsNoTracking()
            .Where(conversation => conversation.User1Id == userId || conversation.User2Id == userId)
            .Select(conversation => new DirectConversationRow(
                conversation.Id,
                conversation.User1Id == userId ? conversation.User2Id : conversation.User1Id,
                conversation.User1Id == userId ? conversation.User2.DisplayName : conversation.User1.DisplayName,
                conversation.CreatedAt,
                conversation.Messages.Max(message => (DateTimeOffset?)message.CreatedAt),
                conversation.Messages
                    .OrderByDescending(message => message.SequenceNo)
                    .Select(message => (long?)message.Id)
                    .FirstOrDefault()))
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<ChannelConversationRow>> ListChannelConversationsAsync(
        long userId, CancellationToken cancellationToken) =>
        await db.ChannelMembers.AsNoTracking()
            .Where(member => member.UserId == userId)
            .Select(member => new ChannelConversationRow(
                member.Channel.Id,
                member.Channel.Name,
                member.Channel.CreatedAt,
                member.Channel.Messages.Max(message => (DateTimeOffset?)message.CreatedAt),
                member.Channel.Messages
                    .OrderByDescending(message => message.SequenceNo)
                    .Select(message => (long?)message.Id)
                    .FirstOrDefault()))
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<Message>> FindMessagesAsync(
        IReadOnlyCollection<long> messageIds, CancellationToken cancellationToken) =>
        await db.Messages.AsNoTracking()
            .Include(message => message.Sender)
            .Where(message => messageIds.Contains(message.Id))
            .ToListAsync(cancellationToken);

    public async Task<PrivateConversation> AddDirectConversationAsync(
        long user1Id, long user2Id, CancellationToken cancellationToken)
    {
        var conversation = new PrivateConversation { User1Id = user1Id, User2Id = user2Id };
        db.PrivateConversations.Add(conversation);
        try
        {
            await db.SaveChangesAsync(cancellationToken);
            return conversation;
        }
        catch (DbUpdateException exception) when (IsUniqueViolation(exception))
        {
            // The unique index (User1Id, User2Id) rejected a second row for the same pair.
            db.Entry(conversation).State = EntityState.Detached;
            throw new DirectConversationAlreadyExistsException();
        }
    }

    private static bool IsUniqueViolation(DbUpdateException exception) =>
        exception.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation };
}
