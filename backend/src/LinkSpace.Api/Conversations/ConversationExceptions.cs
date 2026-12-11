namespace LinkSpace.Api.Conversations;

/// <summary>A business rule was broken by the request data (returned as 400).</summary>
public sealed class ConversationValidationException(string field, string message) : Exception(message)
{
    public string Field { get; } = field;
}

/// <summary>The other user does not exist (returned as 404).</summary>
public sealed class ConversationUserNotFoundException()
    : Exception(ConversationConstants.Messages.UserNotFound);

/// <summary>Another request created the same conversation at the same moment.</summary>
public sealed class DirectConversationAlreadyExistsException() : Exception;
