namespace LinkSpace.Api.Channels;

/// <summary>
/// All strings of the channels module are kept here instead of being
/// written as literals in the code (lecture rule: no string literals).
/// </summary>
public static class ChannelConstants
{
    public const int NameMinLength = 3;
    public const int NameMaxLength = 40;
    public const int DescriptionMaxLength = 500;
    public const int PageSizeMin = 1;
    public const int PageSizeMax = 100;
    public const int PageSizeDefault = 50;

    public static class Messages
    {
        public const string InvalidRequest = "Pateikti duomenys neteisingi.";
        public const string InvalidName = "Kanalo pavadinimas turi būti nuo 3 iki 40 simbolių.";
        public const string DescriptionTooLong = "Kanalo aprašymas negali būti ilgesnis nei 500 simbolių.";
        public const string InvalidLimit = "Parametras limit turi būti nuo 1 iki 100.";
        public const string InvalidCursor = "Neteisingas puslapio žymeklis.";
        public const string NameTaken = "Kanalo pavadinimas jau užimtas.";
        public const string ChannelNotFound = "Kanalas nerastas.";
        public const string NotAMember = "Jūs nesate šio kanalo narys.";
        public const string OnlyOwnerCanManageMembers = "Narius pridėti ir šalinti gali tik kanalo savininkas.";
        public const string InvalidUserId = "Nurodykite teisingą vartotojo ID.";
        public const string UserNotFound = "Vartotojas nerastas.";
        public const string MemberNotFound = "Šis vartotojas nėra kanalo narys.";
        public const string OnlyOwnerCanTransfer = "Savininko teises perduoti gali tik kanalo savininkas.";
        public const string NewOwnerMustBeMember = "Naujas savininkas turi būti šio kanalo narys.";
        public const string AlreadyOwner = "Jūs jau esate šio kanalo savininkas.";
        public const string OwnerMustTransfer =
            "Kanalo savininkas negali išeiti, kol neperdavė savininko teisių kitam nariui.";
    }

    public static class ErrorCodes
    {
        public const string ChannelNameTaken = "CHANNEL_NAME_TAKEN";
        public const string OwnerMustTransfer = "OWNER_MUST_TRANSFER";
        public const string Forbidden = "FORBIDDEN";
        public const string NotAMember = "NOT_A_MEMBER";
    }

    public static class Fields
    {
        public const string Name = "name";
        public const string Description = "description";
        public const string Limit = "limit";
        public const string Cursor = "cursor";
        public const string UserId = "user_id";
        public const string MemberCount = "member_count";
        public const string IsMember = "is_member";
        public const string CreatedAt = "created_at";
        public const string JoinedAt = "joined_at";
        public const string NextCursor = "next_cursor";
    }

    public static class Roles
    {
        public const string Owner = "owner";
        public const string Member = "member";
    }

    public static class Routes
    {
        public const string Channels = "/api/v1/channels";
        public const string Root = "";
        public const string ById = "/{channelId:long}";
        public const string Join = "/{channelId:long}/join";
        public const string Leave = "/{channelId:long}/leave";
        public const string Members = "/{channelId:long}/members";
        public const string Member = "/{channelId:long}/members/{userId:long}";
        public const string Owner = "/{channelId:long}/owner";
    }

    public static class OpenApi
    {
        public const string Tag = "Channels";
        public const string ListName = "ListPublicChannels";
        public const string ListSummary = "Browse the public channel catalog";
        public const string CreateName = "CreatePublicChannel";
        public const string CreateSummary = "Create a public channel";
        public const string GetName = "GetChannel";
        public const string GetSummary = "Get a channel";
        public const string JoinName = "JoinChannel";
        public const string JoinSummary = "Join a public channel";
        public const string LeaveName = "LeaveChannel";
        public const string LeaveSummary = "Leave a public channel";
        public const string ListMembersName = "ListChannelMembers";
        public const string ListMembersSummary = "List channel members";
        public const string AddMemberName = "AddChannelMember";
        public const string AddMemberSummary = "Add a user to a channel";
        public const string RemoveMemberName = "RemoveChannelMember";
        public const string RemoveMemberSummary = "Remove a member from a channel";
        public const string TransferOwnershipName = "TransferChannelOwnership";
        public const string TransferOwnershipSummary = "Transfer channel ownership";
    }
}
