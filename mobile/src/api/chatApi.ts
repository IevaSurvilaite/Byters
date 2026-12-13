import type {
  Channel,
  ChannelMember,
  ChannelPage,
  ConversationPage,
  CreateChannelRequest,
  DirectConversation,
  LoginRequest,
  MessageResponse,
  RegisterRequest,
  Session,
} from "./types";

/** Endpoints of the merged and pending backend modules; add more as they are merged. */
export interface ChatApi {
  login(body: LoginRequest): Promise<Session>;
  register(body: RegisterRequest): Promise<MessageResponse>;
  resendVerification(email: string): Promise<MessageResponse>;
  verifyEmail(token: string): Promise<Session>;
  logout(): Promise<void>;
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
}
