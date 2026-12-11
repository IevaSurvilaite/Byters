namespace LinkSpace.Api.Conversations;

/// <summary>
/// All strings of the conversations module are kept here instead of being
/// written as literals in the code (lecture rule: no string literals).
/// </summary>
public static class ConversationConstants
{
    public static class Messages
    {
        public const string InvalidRequest = "Pateikti duomenys neteisingi.";
        public const string InvalidUserId = "Nurodykite teisingą vartotojo ID.";
        public const string CannotStartConversationWithSelf = "Negalima pradėti pokalbio su savimi.";
        public const string UserNotFound = "Vartotojas nerastas.";
    }

    public static class JsonFields
    {
        public const string UserId = "user_id";
        public const string DisplayName = "display_name";
        public const string CreatedAt = "created_at";
        public const string LastMessage = "last_message";
    }

    public static class Routes
    {
        public const string Conversations = "/api/v1/conversations";
        public const string Direct = "/direct";
        public const string MessagesSuffix = "/messages";
    }

    public static class OpenApi
    {
        public const string Tag = "Conversations";
        public const string CreateOrGetDirectName = "CreateOrGetDirectConversation";
        public const string CreateOrGetDirectSummary = "Create or return the unique direct conversation with another user";
    }

    public const string DirectConversationType = "direct";
}
