namespace LinkSpace.Api.Conversations;

/// <summary>
/// All strings of the conversations module are kept here instead of being
/// written as literals in the code (lecture rule: no string literals).
/// </summary>
public static class ConversationConstants
{
    public const int PageSizeMin = 1;
    public const int PageSizeMax = 100;
    public const int PageSizeDefault = 50;
    public const int SearchQueryMaxLength = 254;

    public static class Messages
    {
        public const string InvalidRequest = "Pateikti duomenys neteisingi.";
        public const string InvalidUserId = "Nurodykite teisingą vartotojo ID.";
        public const string CannotStartConversationWithSelf = "Negalima pradėti pokalbio su savimi.";
        public const string UserNotFound = "Vartotojas nerastas.";
        public const string InvalidLimit = "Parametras limit turi būti nuo 1 iki 100.";
        public const string InvalidCursor = "Neteisingas puslapio žymeklis.";
        public const string InvalidSearchQuery = "Įveskite nuo 1 iki 254 simbolių paieškos tekstą.";
    }

    public static class JsonFields
    {
        public const string UserId = "user_id";
        public const string DisplayName = "display_name";
        public const string CreatedAt = "created_at";
        public const string LastMessage = "last_message";
        public const string ChannelId = "channel_id";
        public const string NextCursor = "next_cursor";
        public const string Limit = "limit";
        public const string Cursor = "cursor";
        public const string Query = "query";
    }

    public static class Routes
    {
        public const string Conversations = "/api/v1/conversations";
        public const string Root = "";
        public const string Direct = "/direct";
        public const string MessagesSuffix = "/messages";
        public const string Users = "/api/v1/users";
    }

    public static class OpenApi
    {
        public const string Tag = "Conversations";
        public const string CreateOrGetDirectName = "CreateOrGetDirectConversation";
        public const string CreateOrGetDirectSummary = "Create or return the unique direct conversation with another user";
        public const string ListName = "ListConversations";
        public const string ListSummary = "List the current user's direct conversations and channel memberships";
        public const string UsersTag = "Users";
        public const string SearchUsersName = "SearchUsers";
        public const string SearchUsersSummary = "Search users to start a direct conversation";
    }

    public const string DirectConversationType = "direct";
    public const string ChannelConversationType = "channel";
}
