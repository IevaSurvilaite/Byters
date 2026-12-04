namespace LinkSpace.Api.Data.Entities;

public sealed class ChannelMember
{
    public long ChannelId { get; set; }
    public long UserId { get; set; }
    public ChannelMemberRole Role { get; set; }
    public DateTimeOffset JoinedAt { get; set; } = DateTimeOffset.UtcNow;

    public Channel Channel { get; set; } = null!;
    public User User { get; set; } = null!;
}

public enum ChannelMemberRole
{
    Member,
    Owner
}
