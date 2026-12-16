namespace LinkSpace.Api.Messaging;

public static class MessageConstants
{
    public const int ContentMaxLength = 4000;
    public const int PageSizeDefault = 30;
    public const int PageSizeMin = 1;
    public const int PageSizeMax = 30;
    public const long MaxAttachmentSizeBytes = 10 * 1024 * 1024;
    public const int AttachmentFileNameMaxLength = 255;
    public const string ClientMessageIdIndex = "IX_messages_SenderId_client_message_id";

    public static class Messages
    {
        public const string InvalidRequest = "Pateikti duomenys neteisingi.";
        public const string InvalidContent = "Žinutės tekstas negali būti tuščias.";
        public const string ContentTooLong = "Žinutė negali būti ilgesnė nei 4000 simbolių.";
        public const string InvalidClientMessageId = "Nurodykite teisingą žinutės identifikatorių.";
        public const string InvalidCursor = "Nurodykite vieną teisingą žinučių puslapio žymeklį.";
        public const string InvalidLimit = "Parametras limit turi būti nuo 1 iki 30.";
        public const string MessageNotFound = "Žinutė nerasta.";
        public const string ConversationNotFound = "Pokalbis nerastas.";
        public const string ChannelNotFound = "Kanalas nerastas.";
        public const string NotAMember = "Jūs nesate šio pokalbio narys.";
        public const string NotAParticipant = "Jūs nesate šio pokalbio dalyvis.";
        public const string NotAuthor = "Galite keisti arba ištrinti tik savo žinutes.";
        public const string MessageDeleted = "Ištrintos žinutės redaguoti negalima.";
        public const string ClientMessageIdConflict =
            "Šis žinutės identifikatorius jau panaudotas kitame pokalbyje.";
        public const string AttachmentTooLarge = "Failas viršija didžiausią leidžiamą dydį.";
        public const string UnsupportedAttachmentType = "Šio tipo failų siųsti negalima.";
        public const string InvalidAttachmentName = "Nurodytas neteisingas failo pavadinimas.";
        public const string TooManyAttachments = "Prie vienos žinutės galima pridėti tik vieną failą.";
    }

    public static class Fields
    {
        public const string Content = "content";
        public const string ClientMessageId = "client_message_id";
        public const string File = "file";
        public const string BeforeSequence = "before_seq";
        public const string AfterSequence = "after_seq";
        public const string Limit = "limit";
        public const string ConversationId = "conversation_id";
        public const string ChannelId = "channel_id";
        public const string SequenceNumber = "seq";
        public const string IsEdited = "is_edited";
        public const string IsDeleted = "is_deleted";
        public const string CreatedAt = "created_at";
        public const string EditedAt = "edited_at";
        public const string DeletedAt = "deleted_at";
    }

    public static class Routes
    {
        public const string Conversations = "/api/v1/conversations";
        public const string Channels = "/api/v1/channels";
        public const string Messages = "/api/v1/messages";
        public const string ConversationMessages = "/{conversationId:long}/messages";
        public const string ChannelMessages = "/{channelId:long}/messages";
        public const string MessageById = "/{messageId:long}";
        public const string AttachmentDownload = "/{attachmentId:long}/download";
    }

    public static class OpenApi
    {
        public const string Tag = "Messages";
        public const string ListDirectName = "ListDirectMessages";
        public const string ListDirectSummary = "List messages in a direct conversation";
        public const string SendDirectName = "SendDirectMessage";
        public const string SendDirectSummary = "Send a message to a direct conversation";
        public const string ListChannelName = "ListChannelMessages";
        public const string ListChannelSummary = "List messages in a channel";
        public const string SendChannelName = "SendChannelMessage";
        public const string SendChannelSummary = "Send a message to a channel";
        public const string EditName = "EditMessage";
        public const string EditSummary = "Edit a message authored by the current user";
        public const string DeleteName = "DeleteMessage";
        public const string DeleteSummary = "Delete a message authored by the current user";
        public const string DownloadAttachmentName = "DownloadAttachment";
        public const string DownloadAttachmentSummary = "Download an attachment with current conversation access";
    }

    public static class Events
    {
        public const string Created = "MessageCreated";
        public const string Updated = "MessageUpdated";
        public const string Deleted = "MessageDeleted";
    }

    public static class ErrorCodes
    {
        public const string Forbidden = "FORBIDDEN";
        public const string NotAMember = "NOT_A_MEMBER";
        public const string MessageDeleted = "MESSAGE_DELETED";
        public const string ClientMessageIdConflict = "CLIENT_MESSAGE_ID_CONFLICT";
        public const string FileTooLarge = "FILE_TOO_LARGE";
        public const string UnsupportedFileType = "UNSUPPORTED_FILE_TYPE";
    }
}
