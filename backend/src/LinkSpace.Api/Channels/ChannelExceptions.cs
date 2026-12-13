namespace LinkSpace.Api.Channels;

/// <summary>Base class for all business errors of the channels module.</summary>
public abstract class ChannelException(string message) : Exception(message);

/// <summary>Channel or membership does not exist (returned as 404).</summary>
public sealed class ChannelNotFoundException(string message) : ChannelException(message);

/// <summary>BR-5: the channel name is already used (returned as 409).</summary>
public sealed class ChannelNameTakenException()
    : ChannelException(ChannelConstants.Messages.NameTaken);

/// <summary>BR-6 / BR-13: the owner cannot leave before transferring ownership (returned as 409).</summary>
public sealed class OwnerMustTransferException()
    : ChannelException(ChannelConstants.Messages.OwnerMustTransfer);

/// <summary>Another request added the same member at the same moment (handled inside the service).</summary>
public sealed class ChannelMemberAlreadyExistsException() : Exception;
