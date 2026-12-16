namespace LinkSpace.Api.Data.Entities;

public sealed class Message
{
    public long Id { get; set; }
    public long SenderId { get; set; }
    public long? PrivateConversationId { get; set; }
    public long? ChannelId { get; set; }
    public Guid ClientMessageId { get; set; }
    public long SequenceNo { get; set; }
    public string? Content { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? EditedAt { get; set; }
    public DateTimeOffset? DeletedAt { get; set; }

    public User Sender { get; set; } = null!;
    public PrivateConversation? PrivateConversation { get; set; }
    public Channel? Channel { get; set; }
    public FileAttachment? Attachment { get; set; }
}
