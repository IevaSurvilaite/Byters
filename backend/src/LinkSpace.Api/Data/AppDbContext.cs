using LinkSpace.Api.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace LinkSpace.Api.Data;

public sealed class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();
    public DbSet<EmailVerificationToken> EmailVerificationTokens => Set<EmailVerificationToken>();
    public DbSet<AuthenticationSession> AuthenticationSessions => Set<AuthenticationSession>();
    public DbSet<PrivateConversation> PrivateConversations => Set<PrivateConversation>();
    public DbSet<Channel> Channels => Set<Channel>();
    public DbSet<ChannelMember> ChannelMembers => Set<ChannelMember>();
    public DbSet<Message> Messages => Set<Message>();
    public DbSet<FileAttachment> FileAttachments => Set<FileAttachment>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<User>(entity =>
        {
            entity.ToTable("users");
            entity.HasKey(user => user.Id);
            entity.Property(user => user.Email).HasMaxLength(254).IsRequired();
            entity.Property(user => user.NormalizedEmail).HasMaxLength(254).IsRequired();
            entity.Property(user => user.DisplayName).HasMaxLength(50).IsRequired();
            entity.Property(user => user.PasswordHash).IsRequired();
            entity.Property(user => user.PasswordSalt).HasMaxLength(44).IsRequired();
            entity.HasIndex(user => user.NormalizedEmail).IsUnique();
        });

        modelBuilder.Entity<EmailVerificationToken>(entity =>
        {
            entity.ToTable("email_verification_tokens");
            entity.HasKey(token => token.Id);
            entity.Property(token => token.TokenHash).HasMaxLength(64).IsRequired();
            entity.HasIndex(token => token.TokenHash).IsUnique();
            entity.HasIndex(token => new { token.UserId, token.CreatedAt });
            entity.HasOne(token => token.User)
                .WithMany()
                .HasForeignKey(token => token.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<AuthenticationSession>(entity =>
        {
            entity.ToTable("authentication_sessions");
            entity.HasKey(session => session.Id);
            entity.Property(session => session.TokenHash).HasMaxLength(64).IsRequired();
            entity.HasIndex(session => session.TokenHash).IsUnique();
            entity.HasIndex(session => session.UserId);
            entity.HasOne(session => session.User)
                .WithMany()
                .HasForeignKey(session => session.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<PrivateConversation>(entity =>
        {
            entity.ToTable("private_conversations", table =>
                table.HasCheckConstraint(
                    "ck_private_conversations_canonical_pair",
                    "\"User1Id\" < \"User2Id\""));
            entity.HasKey(conversation => conversation.Id);
            entity.HasIndex(conversation => new { conversation.User1Id, conversation.User2Id }).IsUnique();
            entity.HasOne(conversation => conversation.User1)
                .WithMany()
                .HasForeignKey(conversation => conversation.User1Id)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(conversation => conversation.User2)
                .WithMany()
                .HasForeignKey(conversation => conversation.User2Id)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Channel>(entity =>
        {
            entity.ToTable("channels");
            entity.HasKey(channel => channel.Id);
            entity.Property(channel => channel.Name).HasMaxLength(40).IsRequired();
            entity.Property(channel => channel.NormalizedName).HasMaxLength(40).IsRequired();
            entity.Property(channel => channel.Description).HasMaxLength(500);
            entity.HasIndex(channel => channel.NormalizedName).IsUnique();
        });

        modelBuilder.Entity<ChannelMember>(entity =>
        {
            entity.ToTable("channel_members", table =>
                table.HasCheckConstraint(
                    "ck_channel_members_role",
                    "\"Role\" IN ('Member', 'Owner')"));
            entity.HasKey(member => new { member.ChannelId, member.UserId });
            entity.Property(member => member.Role).HasConversion<string>().HasMaxLength(10);
            entity.HasIndex(member => member.ChannelId)
                .IsUnique()
                .HasFilter("\"Role\" = 'Owner'");
            entity.HasOne(member => member.Channel)
                .WithMany(channel => channel.Members)
                .HasForeignKey(member => member.ChannelId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(member => member.User)
                .WithMany()
                .HasForeignKey(member => member.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Message>(entity =>
        {
            entity.ToTable("messages", table =>
                table.HasCheckConstraint(
                    "ck_messages_one_parent",
                    "(\"PrivateConversationId\" IS NULL) <> (\"ChannelId\" IS NULL)"));
            entity.HasKey(message => message.Id);
            entity.Property(message => message.ClientMessageId).HasColumnName("client_message_id");
            entity.Property(message => message.Content).HasMaxLength(4000);
            entity.HasIndex(message => new { message.SenderId, message.ClientMessageId }).IsUnique();
            entity.HasIndex(message => new { message.PrivateConversationId, message.SequenceNo })
                .IsUnique()
                .HasFilter("\"PrivateConversationId\" IS NOT NULL");
            entity.HasIndex(message => new { message.ChannelId, message.SequenceNo })
                .IsUnique()
                .HasFilter("\"ChannelId\" IS NOT NULL");
            entity.HasOne(message => message.Sender)
                .WithMany()
                .HasForeignKey(message => message.SenderId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(message => message.PrivateConversation)
                .WithMany(conversation => conversation.Messages)
                .HasForeignKey(message => message.PrivateConversationId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(message => message.Channel)
                .WithMany(channel => channel.Messages)
                .HasForeignKey(message => message.ChannelId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<FileAttachment>(entity =>
        {
            entity.ToTable("file_attachments", table =>
                table.HasCheckConstraint(
                    "ck_file_attachments_size_bytes",
                    $"\"SizeBytes\" >= 0 AND \"SizeBytes\" <= {LinkSpace.Api.Messaging.MessageConstants.MaxAttachmentSizeBytes}"));
            entity.HasKey(attachment => attachment.Id);
            entity.Property(attachment => attachment.FileName).HasMaxLength(255).IsRequired();
            entity.Property(attachment => attachment.ContentType).HasMaxLength(127).IsRequired();
            entity.Property(attachment => attachment.StorageKey).HasMaxLength(32).IsRequired();
            entity.HasIndex(attachment => attachment.MessageId).IsUnique();
            entity.HasIndex(attachment => attachment.StorageKey).IsUnique();
            entity.HasOne(attachment => attachment.Message)
                .WithOne(message => message.Attachment)
                .HasForeignKey<FileAttachment>(attachment => attachment.MessageId)
                .OnDelete(DeleteBehavior.Cascade);
        });
    }
}
