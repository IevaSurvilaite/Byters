import type {
  ConversationPage,
  DirectConversation,
  LoginRequest,
  Message,
  MessagePage,
  MessagePageQuery,
  RegisterRequest,
  SendMessageRequest,
  Session,
  User,
  UserPage,
} from "./types";

export type ConversationRef =
  | { type: "direct"; id: number }
  | { type: "channel"; id: number };

export interface ChatApi {
  login(body: LoginRequest): Promise<Session>;
  register(body: RegisterRequest): Promise<User>;
  logout(): Promise<void>;
  getConversations(cursor?: string): Promise<ConversationPage>;
  searchUsers(query: string): Promise<UserPage>;
  createDirectConversation(userId: number): Promise<DirectConversation>;
  getMessages(conversation: ConversationRef, query?: MessagePageQuery): Promise<MessagePage>;
  sendMessage(conversation: ConversationRef, body: SendMessageRequest): Promise<Message>;
  editMessage(messageId: number, content: string): Promise<Message>;
  deleteMessage(messageId: number): Promise<void>;
}
