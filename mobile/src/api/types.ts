export type IsoDateTime = string;

export type ErrorCode =
  | "VALIDATION_ERROR"
  | "EMAIL_TAKEN"
  | "INVALID_CREDENTIALS"
  | "SESSION_EXPIRED"
  | "UNAUTHORIZED"
  | "FORBIDDEN"
  | "NOT_FOUND"
  | "CHANNEL_NAME_TAKEN"
  | "NOT_A_MEMBER"
  | "OWNER_MUST_TRANSFER"
  | "MESSAGE_DELETED"
  | "FILE_TOO_LARGE"
  | "UNSUPPORTED_FILE_TYPE";

export interface ApiErrorBody {
  error: ErrorCode;
  message: string;
  details?: Record<string, string>;
}

export interface Health {
  status: "UP" | "DEGRADED" | "DOWN";
  components: Record<string, "UP" | "DOWN">;
}

export interface RegisterRequest {
  email: string;
  display_name: string;
  password: string;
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

export interface UserPage {
  items: PublicUser[];
  next_cursor?: string;
}

export interface CreateDirectConversationRequest {
  user_id: number;
}

export interface DirectConversation {
  id: number;
  type: "direct";
  participant: PublicUser;
  last_message?: Message | null;
  created_at: IsoDateTime;
}

export interface ChannelConversation {
  type: "channel";
  channel_id: number;
  title: string;
  last_message?: Message | null;
  created_at: IsoDateTime;
}

export type Conversation = DirectConversation | ChannelConversation;

export interface ConversationPage {
  items: Conversation[];
  next_cursor?: string;
}

export interface CreateChannelRequest {
  name: string;
  description?: string;
}

export interface Channel {
  id: number;
  name: string;
  description: string | null;
  member_count: number;
  is_member: boolean;
  created_at: IsoDateTime;
}

export interface ChannelPage {
  items: Channel[];
  next_cursor?: string;
}

export interface ChannelMember {
  user: PublicUser;
  role: "owner" | "member";
  joined_at: IsoDateTime;
}

export interface AddChannelMemberRequest {
  user_id: number;
}

export interface TransferOwnershipRequest {
  user_id: number;
}

export interface FileAttachment {
  id: number;
  file_name: string;
  size_bytes: number;
  content_type: string;
  download_url?: string;
  created_at: IsoDateTime;
}

export interface Message {
  id: number;
  sender: PublicUser;
  conversation_id?: number | null;
  channel_id?: number | null;
  client_message_id?: string;
  seq: number;
  content: string | null;
  is_edited?: boolean;
  is_deleted: boolean;
  attachment?: FileAttachment | null;
  created_at: IsoDateTime;
  edited_at?: IsoDateTime | null;
  deleted_at?: IsoDateTime | null;
}

export interface MessagePage {
  items: Message[];
  has_older?: boolean;
  next_before_seq?: number | null;
  has_newer?: boolean;
  next_after_seq?: number | null;
}

export interface MessagePageQuery {
  before_seq?: number;
  after_seq?: number;
  limit?: number;
}

export interface UploadFile {
  uri: string;
  name: string;
  type: string;
}

export interface SendMessageRequest {
  client_message_id: string;
  content?: string;
  file?: UploadFile;
}

export interface EditMessageRequest {
  content: string;
}

export interface ChatHubEvents {
  ConversationCreated: (conversation: Conversation) => void;
  ConversationUpdated: (conversation: Conversation) => void;
  MessageCreated: (message: Message) => void;
  MessageUpdated: (message: Message) => void;
  MessageDeleted: (message: Message) => void;
}
