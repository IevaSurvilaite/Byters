export type IsoDateTime = string;

/** Error codes the server can return today (backend ApiErrorCodes). */
export type ErrorCode =
  | "VALIDATION_ERROR"
  | "EMAIL_TAKEN"
  | "INVALID_CREDENTIALS"
  | "EMAIL_NOT_VERIFIED"
  | "INVALID_VERIFICATION_TOKEN"
  | "EMAIL_DELIVERY_FAILED"
  | "UNAUTHORIZED"
  | "FORBIDDEN"
  | "NOT_FOUND"
  | "NOT_A_MEMBER"
  | "CHANNEL_NAME_TAKEN"
  | "OWNER_MUST_TRANSFER"
  | "MESSAGE_DELETED"
  | "CLIENT_MESSAGE_ID_CONFLICT"
  | "FILE_TOO_LARGE"
  | "UNSUPPORTED_FILE_TYPE";

export interface ApiErrorBody {
  error: ErrorCode;
  message: string;
  details?: Record<string, string>;
}

export interface RegisterRequest {
  email: string;
  display_name: string;
  password: string;
}

export interface MessageResponse {
  message: string;
}

export interface LoginRequest {
  email: string;
  password: string;
}

export interface User {
  id: number;
  email: string;
  display_name: string;
  created_at: IsoDateTime;
}

export interface PublicUser {
  id: number;
  display_name: string;
}

export interface Session {
  access_token: string;
  token_type: "Bearer";
  expires_at: IsoDateTime;
  user: User;
}

/** GET /users?query=: other users matching a display name or email; emails are never returned. */
export interface UserPage {
  items: PublicUser[];
  next_cursor?: string | null;
}

/** POST /conversations/direct: 201 when created, 200 when it already existed. */
export interface DirectConversation {
  id: number;
  type: "direct";
  participant: PublicUser;
  /** Always null until the messages module exists on the server. */
  /** The newest message, or null when there are none yet (FR-2.4). */
  last_message: ChatMessage | null;
  created_at: IsoDateTime;
}

/** A channel the user is a member of, as a conversation list item. */
export interface ChannelConversation {
  type: "channel";
  channel_id: number;
  title: string;
  /** Always null until the messages module exists on the server. */
  /** The newest message, or null when there are none yet (FR-2.4). */
  last_message: ChatMessage | null;
  created_at: IsoDateTime;
}

export type Conversation = DirectConversation | ChannelConversation;

/** GET /conversations: sorted by the server, conversations without messages last. */
export interface ConversationPage {
  items: Conversation[];
  next_cursor: string | null;
}

export interface CreateChannelRequest {
  name: string;
  description?: string;
}

/** A public channel as seen by the current user. */
export interface Channel {
  id: number;
  name: string;
  description: string | null;
  member_count: number;
  is_member: boolean;
  created_at: IsoDateTime;
}

/** GET /channels: ordered by channel ID; next_cursor is null on the last page. */
export interface ChannelPage {
  items: Channel[];
  next_cursor: string | null;
}

export type ChannelRole = "owner" | "member";

export interface ChannelMember {
  user: PublicUser;
  role: ChannelRole;
  joined_at: IsoDateTime;
}

/** Which chat a message belongs to: a direct conversation or a channel. */
export interface ConversationRef {
  type: "direct" | "channel";
  id: number;
}

/** A file attached to a message (openapi: FileAttachment). download_url needs the bearer token. */
export interface FileAttachment {
  id: number;
  file_name: string;
  size_bytes: number;
  content_type: string;
  /** API path such as /api/v1/files/5/download; not a public link. */
  download_url: string;
  created_at: IsoDateTime;
}

/** A file the user picked on the device, before it is uploaded. */
export interface PickedFile {
  /** Local file URI (phone) or object URL (web). */
  uri: string;
  name: string;
  size: number;
  mimeType: string;
  /** The browser File; only on web, where FormData needs the real object. */
  webFile?: Blob;
}

/** A chat message. Deleted messages keep their place but lose their content (BR-10). */
export interface ChatMessage {
  id: number;
  sender: PublicUser;
  conversation_id: number | null;
  channel_id: number | null;
  client_message_id: string;
  /** Order inside one conversation or channel, starting at 1. */
  seq: number;
  content: string | null;
  is_edited: boolean;
  is_deleted: boolean;
  created_at: IsoDateTime;
  edited_at: IsoDateTime | null;
  deleted_at: IsoDateTime | null;
  /** At most one file; null or missing when there is none or the message is deleted. */
  attachment?: FileAttachment | null;
}

/** GET .../messages: items are oldest first; pages hold up to 30 messages (FR-4.2). */
export interface MessagePage {
  items: ChatMessage[];
  has_older: boolean;
  next_before_seq: number | null;
  has_newer: boolean;
  next_after_seq: number | null;
}

/** Use before_seq for older pages or after_seq to catch up, never both. */
export interface MessagePageQuery {
  before_seq?: number;
  after_seq?: number;
  limit?: number;
}

/** Sending again with the same client_message_id returns the first message (no duplicate). */
export interface SendMessageRequest {
  client_message_id: string;
  /** May be empty only when a file is attached. */
  content: string;
  file?: PickedFile;
}

/** Events the SignalR hub sends to every participant of the conversation (FR-6.1). */
export interface ChatHubEvents {
  MessageCreated: (message: ChatMessage) => void;
  MessageUpdated: (message: ChatMessage) => void;
  MessageDeleted: (message: ChatMessage) => void;
}
