namespace LinkSpace.Api.Messaging;

public abstract class MessageException(string message) : Exception(message);

public sealed class MessageValidationException(string field, string message) : MessageException(message)
{
    public string Field { get; } = field;
}

public sealed class MessageNotFoundException(string message) : MessageException(message);

public sealed class MessageForbiddenException(
    string message,
    string errorCode = MessageConstants.ErrorCodes.Forbidden) : MessageException(message)
{
    public string ErrorCode { get; } = errorCode;
}

public sealed class MessageDeletedException(string message) : MessageException(message);

public sealed class ClientMessageIdConflictException(string message) : MessageException(message);

public sealed class AttachmentTooLargeException() :
    MessageException(MessageConstants.Messages.AttachmentTooLarge);

public sealed class UnsupportedAttachmentTypeException() :
    MessageException(MessageConstants.Messages.UnsupportedAttachmentType);

