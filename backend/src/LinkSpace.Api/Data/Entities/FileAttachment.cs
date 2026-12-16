namespace LinkSpace.Api.Data.Entities;

public sealed class FileAttachment
{
    public long Id { get; set; }
    public long MessageId { get; set; }
    public required string FileName { get; set; }
    public long SizeBytes { get; set; }
    public required string ContentType { get; set; }
    public required string StorageKey { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;

    public Message Message { get; set; } = null!;
}
