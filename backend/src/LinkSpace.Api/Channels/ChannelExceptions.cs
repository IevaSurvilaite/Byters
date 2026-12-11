namespace LinkSpace.Api.Channels;

/// <summary>Base class for all business errors of the channels module.</summary>
public abstract class ChannelException(string message) : Exception(message);

/// <summary>Channel, membership or user does not exist (returned as 404).</summary>
public sealed class ChannelNotFoundException(string message) : ChannelException(message);

/// <summary>The user is not a member of the channel (returned as 403 NOT_A_MEMBER).</summary>
public sealed class NotAChannelMemberException()
    : ChannelException(ChannelConstants.Messages.NotAMember);

/// <summary>FR-3.4 / FR-3.6: only the owner can do this action (returned as 403 FORBIDDEN).</summary>
public sealed class NotChannelOwnerException(string message) : ChannelException(message);

/// <summary>Request data broke a business rule (returned as 400 VALIDATION_ERROR).</summary>
public sealed class ChannelValidationException(string field, string message) : ChannelException(message)
{
    public string Field { get; } = field;
}

/// <summary>BR-5: the channel name is already used (returned as 409).</summary>
public sealed class ChannelNameTakenException()
    : ChannelException(ChannelConstants.Messages.NameTaken);

/// <summary>BR-6 / BR-13: the owner cannot leave before transferring ownership (returned as 409).</summary>
public sealed class OwnerMustTransferException()
    : ChannelException(ChannelConstants.Messages.OwnerMustTransfer);

/// <summary>Another request added the same member at the same moment (handled inside the service).</summary>
public sealed class ChannelMemberAlreadyExistsException() : Exception;
