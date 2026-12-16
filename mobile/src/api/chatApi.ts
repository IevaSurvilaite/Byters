import type {
  Channel,
  ChannelMember,
  ChannelPage,
  ChatMessage,
  ConversationPage,
  ConversationRef,
  CreateChannelRequest,
  DirectConversation,
  FileAttachment,
  LoginRequest,
  MessagePage,
  MessagePageQuery,
  MessageResponse,
  RegisterRequest,
  SendMessageRequest,
  Session,
  UserPage,
} from "./types";

/** Endpoints of the merged and pending backend modules; add more as they are merged. */
export interface ChatApi {
  login(body: LoginRequest): Promise<Session>;
  register(body: RegisterRequest): Promise<MessageResponse>;
  resendVerification(email: string): Promise<MessageResponse>;
  verifyEmail(token: string): Promise<Session>;
  logout(): Promise<void>;
  /** Not on the server yet (no endpoint in openapi.yaml); proposed as DELETE /users/me. */
  deleteAccount(): Promise<void>;
  /** FR-2.1: openapi.yaml searchUsers. Not on the server yet, so it gives 404 until it is. */
  searchUsers(query: string): Promise<UserPage>;
  /** Needs the conversation list on the server; until it is merged it fails with 404. */
  getConversations(cursor?: string): Promise<ConversationPage>;
  createDirectConversation(userId: number): Promise<DirectConversation>;
  listChannels(cursor?: string): Promise<ChannelPage>;
  createChannel(body: CreateChannelRequest): Promise<Channel>;
  getChannel(channelId: number): Promise<Channel>;
  joinChannel(channelId: number): Promise<ChannelMember>;
  leaveChannel(channelId: number): Promise<void>;
  /** Only channel members may list members; others get 403 NOT_A_MEMBER. */
  listChannelMembers(channelId: number): Promise<ChannelMember[]>;
  /** Only the owner may remove members, and not themselves (409 OWNER_MUST_TRANSFER). */
  removeChannelMember(channelId: number, userId: number): Promise<void>;
  /** FR-3.4: only the owner; adding an existing member changes nothing (BR-14). */
  addChannelMember(channelId: number, userId: number): Promise<ChannelMember>;
  /** FR-3.6: only the owner; the new owner must already be a member, the old owner stays a member. */
  transferChannelOwnership(channelId: number, userId: number): Promise<ChannelMember>;
  /** Only participants or channel members may read and write (BR-12). */
  getMessages(conversation: ConversationRef, query?: MessagePageQuery): Promise<MessagePage>;
  /** With a file: at most 10 MB, executables give 415 UNSUPPORTED_FILE_TYPE. */
  sendMessage(conversation: ConversationRef, body: SendMessageRequest): Promise<ChatMessage>;
  /** Downloads with the current token and opens it (share sheet on the phone, download in the browser). */
  openAttachment(attachment: FileAttachment): Promise<void>;
  /** Only the author may edit; deleted messages give 409 MESSAGE_DELETED (BR-9). */
  editMessage(messageId: number, content: string): Promise<ChatMessage>;
  deleteMessage(messageId: number): Promise<void>;
}
