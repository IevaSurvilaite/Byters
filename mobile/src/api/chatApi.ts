import type {
  ConversationPage,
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
  /** Needs Emilija's conversation-list branch on the server; until then it fails with 404. */
  getConversations(cursor?: string): Promise<ConversationPage>;
  createDirectConversation(userId: number): Promise<DirectConversation>;
}
