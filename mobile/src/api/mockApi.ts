import type { MockRealtime } from "../realtime/mockRealtime";
import { ApiError } from "./apiError";
import type { ChatApi } from "./chatApi";
import type {
  Channel,
  ChannelConversation,
  ChannelMember,
  ChatMessage,
  ConversationRef,
  DirectConversation,
  ErrorCode,
  PublicUser,
  Session,
  User,
} from "./types";

const MINUTE = 60 * 1000;
const WRONG_PASSWORD = "neteisingas";
const TAKEN_EMAIL = "uzimtas@test.lt";
const UNVERIFIED_EMAIL = "nepatvirtintas@test.lt";
const INVALID_VERIFICATION_TOKEN = "netinkamas";
const MESSAGE_MAX_LENGTH = 4000;
const PAGE_SIZE = 30;
const REPLY_DELAY_MS = 1500;

const OTHER_USERS: PublicUser[] = [
  { id: 2, display_name: "Ana Petraitė" },
  { id: 3, display_name: "Jonas Kazlauskas" },
  { id: 4, display_name: "Rūta Jankauskienė" },
];

interface MockChannel {
  id: number;
  name: string;
  description: string | null;
  created_at: string;
  members: ChannelMember[];
}

function minutesAgo(minutes: number): string {
  return new Date(Date.now() - minutes * MINUTE).toISOString();
}

function delay(): Promise<void> {
  return new Promise((resolve) => setTimeout(resolve, 300 + Math.random() * 300));
}

function serverError(status: number, code: ErrorCode): ApiError {
  return new ApiError("server", code, { status, code });
}

function member(user: PublicUser, role: ChannelMember["role"], minutes: number): ChannelMember {
  return { user, role, joined_at: minutesAgo(minutes) };
}

function refKey(conversation: ConversationRef): string {
  return `${conversation.type}:${conversation.id}`;
}

/** Offline stand-in for the server, with the same rules as the real endpoints. */
export function createMockApi(realtime: MockRealtime): ChatApi {
  const me: User = {
    id: 1,
    email: "test@linkspace.lt",
    display_name: "Testas",
    created_at: minutesAgo(30 * 24 * 60),
  };
  const mePublic = (): PublicUser => ({ id: me.id, display_name: me.display_name });
  const registeredEmails = new Map<string, string>([[TAKEN_EMAIL, "Užimtas"]]);
  const directConversations: DirectConversation[] = OTHER_USERS.slice(0, 2).map((user, index) => ({
    id: index + 1,
    type: "direct",
    participant: user,
    last_message: null,
    created_at: minutesAgo(3000 - index * 1000),
  }));
  const channels: MockChannel[] = [
    {
      id: 1,
      name: "bendras",
      description: "Bendri komandos reikalai",
      created_at: minutesAgo(5000),
      members: [member(mePublic(), "owner", 5000), member(OTHER_USERS[0], "member", 4000)],
    },
    {
      id: 2,
      name: "projektas",
      description: null,
      created_at: minutesAgo(4000),
      members: [member(OTHER_USERS[1], "owner", 4000), member(OTHER_USERS[2], "member", 3000)],
    },
  ];

  const messages = new Map<string, ChatMessage[]>();
  let nextMessageId = 1;

  function addMessage(conversation: ConversationRef, sender: PublicUser, content: string, clientId: string, minutes = 0) {
    const list = messages.get(refKey(conversation)) ?? [];
    const message: ChatMessage = {
      id: nextMessageId++,
      sender,
      conversation_id: conversation.type === "direct" ? conversation.id : null,
      channel_id: conversation.type === "channel" ? conversation.id : null,
      client_message_id: clientId,
      seq: list.length + 1,
      content,
      is_edited: false,
      is_deleted: false,
      created_at: minutesAgo(minutes),
      edited_at: null,
      deleted_at: null,
    };
    messages.set(refKey(conversation), [...list, message]);
    return message;
  }

  addMessage({ type: "direct", id: 1 }, OTHER_USERS[0], "Labas! Ar jau matei naują dizainą?", "seed-1", 90);
  addMessage({ type: "direct", id: 1 }, mePublic(), "Dar ne, tuoj pažiūrėsiu.", "seed-2", 80);
  addMessage({ type: "channel", id: 1 }, OTHER_USERS[0], "Sveiki visi, rytoj susitikimas 10 val.", "seed-3", 60);

  function session(): Session {
    return {
      access_token: "mock-token",
      token_type: "Bearer",
      expires_at: new Date(Date.now() + 24 * 60 * MINUTE).toISOString(),
      user: { ...me },
    };
  }

  function openDirect(userId: number): DirectConversation {
    if (userId === me.id) throw serverError(400, "VALIDATION_ERROR");
    const participant = OTHER_USERS.find((user) => user.id === userId);
    if (!participant) throw serverError(404, "NOT_FOUND");

    const existing = directConversations.find((item) => item.participant.id === userId);
    if (existing) return existing;

    const created: DirectConversation = {
      id: directConversations.length + 1,
      type: "direct",
      participant,
      last_message: null,
      created_at: new Date().toISOString(),
    };
    directConversations.push(created);
    return created;
  }

  /** BR-12: only participants of a direct chat or members of a channel may read and write. */
  function ensureAccess(conversation: ConversationRef): void {
    if (conversation.type === "direct") {
      if (!directConversations.some((item) => item.id === conversation.id)) {
        throw serverError(404, "NOT_FOUND");
      }
      return;
    }
    if (!myMembership(findChannel(conversation.id))) throw serverError(403, "NOT_A_MEMBER");
  }

  function refOf(message: ChatMessage): ConversationRef {
    return message.conversation_id !== null
      ? { type: "direct", id: message.conversation_id }
      : { type: "channel", id: message.channel_id ?? 0 };
  }

  function findOwnMessage(messageId: number): ChatMessage {
    for (const list of messages.values()) {
      const found = list.find((item) => item.id === messageId);
      if (found) {
        ensureAccess(refOf(found));
        if (found.sender.id !== me.id) throw serverError(403, "FORBIDDEN");
        return found;
      }
    }
    throw serverError(404, "NOT_FOUND");
  }

  function replace(updated: ChatMessage): void {
    const key = refKey(refOf(updated));
    messages.set(key, (messages.get(key) ?? []).map((item) => (item.id === updated.id ? updated : item)));
  }

  function validateContent(content: string): void {
    if (!content.trim() || content.length > MESSAGE_MAX_LENGTH) throw serverError(400, "VALIDATION_ERROR");
  }

  function findChannel(channelId: number): MockChannel {
    const channel = channels.find((item) => item.id === channelId);
    if (!channel) throw serverError(404, "NOT_FOUND");
    return channel;
  }

  function myMembership(channel: MockChannel): ChannelMember | undefined {
    return channel.members.find((item) => item.user.id === me.id);
  }

  function toChannel(channel: MockChannel): Channel {
    return {
      id: channel.id,
      name: channel.name,
      description: channel.description,
      member_count: channel.members.length,
      is_member: Boolean(myMembership(channel)),
      created_at: channel.created_at,
    };
  }

  function myChannelConversations(): ChannelConversation[] {
    return channels
      .filter((channel) => myMembership(channel))
      .map((channel) => ({
        type: "channel",
        channel_id: channel.id,
        title: channel.name,
        last_message: null,
        created_at: channel.created_at,
      }));
  }

  return {
    async login({ email, password }) {
      await delay();
      if (password === WRONG_PASSWORD) throw serverError(401, "INVALID_CREDENTIALS");
      if (email.trim().toLowerCase() === UNVERIFIED_EMAIL) {
        throw serverError(403, "EMAIL_NOT_VERIFIED");
      }
      me.email = email.trim().toLowerCase();
      me.display_name = registeredEmails.get(me.email) ?? me.email.split("@")[0];
      return session();
    },
    async register({ email, display_name }) {
      await delay();
      const normalized = email.trim().toLowerCase();
      if (registeredEmails.has(normalized)) throw serverError(409, "EMAIL_TAKEN");
      registeredEmails.set(normalized, display_name.trim());
      return { message: "Paskyra sukurta. Patvirtinkite el. pašto adresą." };
    },
    async resendVerification() {
      await delay();
      return { message: "Jei paskyra yra, patvirtinimo nuoroda bus išsiųsta." };
    },
    async verifyEmail(token) {
      await delay();
      if (token === INVALID_VERIFICATION_TOKEN) {
        throw serverError(400, "INVALID_VERIFICATION_TOKEN");
      }
      return session();
    },
    async logout() {
      await delay();
    },
    async getConversations() {
      await delay();
      // Like the server: without messages, the newest conversation comes first.
      const items = [...directConversations, ...myChannelConversations()].sort(
        (a, b) => Date.parse(b.created_at) - Date.parse(a.created_at),
      );
      return { items, next_cursor: null };
    },
    async createDirectConversation(userId) {
      await delay();
      return openDirect(userId);
    },
    async listChannels() {
      await delay();
      return { items: channels.map(toChannel), next_cursor: null };
    },
    async createChannel({ name, description }) {
      await delay();
      const trimmed = name.trim();
      if (channels.some((channel) => channel.name.toLowerCase() === trimmed.toLowerCase())) {
        throw serverError(409, "CHANNEL_NAME_TAKEN");
      }
      const created: MockChannel = {
        id: Math.max(0, ...channels.map((channel) => channel.id)) + 1,
        name: trimmed,
        description: description?.trim() || null,
        created_at: new Date().toISOString(),
        members: [member(mePublic(), "owner", 0)],
      };
      channels.push(created);
      return toChannel(created);
    },
    async getChannel(channelId) {
      await delay();
      return toChannel(findChannel(channelId));
    },
    async joinChannel(channelId) {
      await delay();
      const channel = findChannel(channelId);
      const existing = myMembership(channel);
      if (existing) return existing;
      const joined = member(mePublic(), "member", 0);
      channel.members.push(joined);
      return joined;
    },
    async leaveChannel(channelId) {
      await delay();
      const channel = findChannel(channelId);
      const mine = myMembership(channel);
      if (!mine) throw serverError(404, "NOT_FOUND");
      if (mine.role === "owner") throw serverError(409, "OWNER_MUST_TRANSFER");
      channel.members = channel.members.filter((item) => item.user.id !== me.id);
    },
    async listChannelMembers(channelId) {
      await delay();
      const channel = findChannel(channelId);
      if (!myMembership(channel)) throw serverError(403, "NOT_A_MEMBER");
      return [...channel.members].sort((a, b) => (a.role === "owner" ? -1 : b.role === "owner" ? 1 : 0));
    },
    async removeChannelMember(channelId, userId) {
      await delay();
      const channel = findChannel(channelId);
      if (myMembership(channel)?.role !== "owner") throw serverError(403, "FORBIDDEN");
      if (userId === me.id) throw serverError(409, "OWNER_MUST_TRANSFER");
      if (!channel.members.some((item) => item.user.id === userId)) {
        throw serverError(404, "NOT_FOUND");
      }
      channel.members = channel.members.filter((item) => item.user.id !== userId);
    },
    async transferChannelOwnership(channelId, userId) {
      await delay();
      const channel = findChannel(channelId);
      const mine = myMembership(channel);
      if (mine?.role !== "owner") throw serverError(403, "FORBIDDEN");
      const next = channel.members.find((item) => item.user.id === userId);
      if (!next || userId === me.id) throw serverError(400, "VALIDATION_ERROR");
      channel.members = channel.members.map((item) =>
        item === mine ? { ...item, role: "member" } : item === next ? { ...item, role: "owner" } : item,
      );
      return { ...next, role: "owner" };
    },
    async getMessages(conversation, query = {}) {
      await delay();
      ensureAccess(conversation);
      const all = messages.get(refKey(conversation)) ?? [];
      const limit = query.limit ?? PAGE_SIZE;
      if (query.after_seq !== undefined) {
        const newer = all.filter((item) => item.seq > (query.after_seq ?? 0));
        const items = newer.slice(0, limit);
        const hasNewer = newer.length > limit;
        return {
          items,
          has_older: false,
          next_before_seq: null,
          has_newer: hasNewer,
          next_after_seq: hasNewer ? items[items.length - 1].seq : null,
        };
      }
      const older = query.before_seq !== undefined ? all.filter((item) => item.seq < (query.before_seq ?? 0)) : all;
      const items = older.slice(-limit);
      const hasOlder = older.length > limit;
      return {
        items,
        has_older: hasOlder,
        next_before_seq: hasOlder ? items[0].seq : null,
        has_newer: false,
        next_after_seq: null,
      };
    },
    async sendMessage(conversation, { client_message_id, content }) {
      await delay();
      ensureAccess(conversation);
      validateContent(content);
      const existing = [...messages.values()].flat().find(
        (item) => item.sender.id === me.id && item.client_message_id === client_message_id,
      );
      if (existing) return existing;

      const created = addMessage(conversation, mePublic(), content, client_message_id);
      realtime.emit("MessageCreated", created);
      // Offline demo: the other person in a direct chat answers shortly after.
      const other = directConversations.find((item) => conversation.type === "direct" && item.id === conversation.id);
      if (other) {
        setTimeout(() => {
          realtime.emit("MessageCreated", addMessage(conversation, other.participant, "Gavau 👍", `reply-${created.id}`));
        }, REPLY_DELAY_MS);
      }
      return created;
    },
    async editMessage(messageId, content) {
      await delay();
      validateContent(content);
      const message = findOwnMessage(messageId);
      if (message.is_deleted) throw serverError(409, "MESSAGE_DELETED");
      const updated = { ...message, content, is_edited: true, edited_at: new Date().toISOString() };
      replace(updated);
      realtime.emit("MessageUpdated", updated);
      return updated;
    },
    async deleteMessage(messageId) {
      await delay();
      const message = findOwnMessage(messageId);
      if (message.is_deleted) return;
      const deleted = { ...message, content: null, is_deleted: true, deleted_at: new Date().toISOString() };
      replace(deleted);
      realtime.emit("MessageDeleted", deleted);
    },
  };
}
