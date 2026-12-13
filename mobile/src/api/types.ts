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
  | "NOT_FOUND";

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

/** POST /conversations/direct: 201 when created, 200 when it already existed. */
export interface DirectConversation {
  id: number;
  type: "direct";
  participant: PublicUser;
  /** Always null until the messages module exists on the server. */
  last_message: null;
  created_at: IsoDateTime;
}

/** A channel the user is a member of, as a conversation list item. */
export interface ChannelConversation {
  type: "channel";
  channel_id: number;
  title: string;
  /** Always null until the messages module exists on the server. */
  last_message: null;
  created_at: IsoDateTime;
}

export type Conversation = DirectConversation | ChannelConversation;

/** GET /conversations: sorted by the server, conversations without messages last. */
export interface ConversationPage {
  items: Conversation[];
  next_cursor: string | null;
}
