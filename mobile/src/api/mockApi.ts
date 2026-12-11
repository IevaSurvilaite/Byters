import { ApiError } from "./apiError";
import type { MockRealtime } from "../realtime/mockRealtime";
import type { ChatApi, ConversationRef } from "./chatApi";
import type {
  ChannelConversation,
  Conversation,
  DirectConversation,
  ErrorCode,
  Message,
  MessagePage,
  MessagePageQuery,
  PublicUser,
  SendMessageRequest,
  User,
} from "./types";

const MINUTE = 60 * 1000;
const WRONG_PASSWORD = "neteisingas";
const TAKEN_EMAIL = "uzimtas@test.lt";
const SIMULATED_FAILURE_TAG = "#klaida";
const SIMULATED_DISCONNECT_TAG = "#atsijungti";
const SIMULATED_DISCONNECT_MS = 6000;
const REPLY_DELAY_MS = 2500;
const REPLIES = ["Gavau!", "Supratau, ačiū.", "Gerai, sutarta.", "Įdomu, papasakok daugiau."];

const SEED_USERS: PublicUser[] = [
  { id: 2, display_name: "Ana Petraitė" },
  { id: 3, display_name: "Jonas Kazlauskas" },
  { id: 4, display_name: "Rūta Jankauskienė" },
  { id: 5, display_name: "Mantas Vaitkus" },
];

interface SeedMessage {
  senderId: number;
  content: string;
  minutesAgo: number;
  edited?: boolean;
  deleted?: boolean;
}

const SEED_MESSAGES: { conversation: ConversationRef; messages: SeedMessage[] }[] = [
  {
    conversation: { type: "direct", id: 1 },
    messages: [
      { senderId: 2, content: "Labas! Ar jau matei naują dizainą?", minutesAgo: 180 },
      { senderId: 1, content: "Labas, dar ne. Kur jį rasti?", minutesAgo: 175 },
      { senderId: 2, content: "Įkėliau į bendrą aplanką.", minutesAgo: 170, edited: true },
      { senderId: 1, content: "Ši žinutė ištrinta", minutesAgo: 160, deleted: true },
      { senderId: 1, content: "Radau, atrodo gerai!", minutesAgo: 30 },
      { senderId: 2, content: "Super, tada rytoj aptarsim.", minutesAgo: 12 },
    ],
  },
  {
    conversation: { type: "direct", id: 2 },
    messages: [
      { senderId: 3, content: "Ar susitikimas vis dar 14:00?", minutesAgo: 1500 },
      { senderId: 1, content: "Taip, iki pasimatymo.", minutesAgo: 1490 },
    ],
  },
  {
    conversation: { type: "channel", id: 1 },
    messages: Array.from({ length: 45 }, (_, index) => ({
      senderId: [2, 3, 4, 5, 1][(index + 1) % 5],
      content: `Kanalo žinutė nr. ${index + 1}`,
      minutesAgo: (45 - index) * 20,
    })),
  },
  {
    conversation: { type: "channel", id: 2 },
    messages: [{ senderId: 4, content: "Sveiki visi, čia projekto kanalas.", minutesAgo: 3900 }],
  },
];

function minutesAgo(minutes: number): string {
  return new Date(Date.now() - minutes * MINUTE).toISOString();
}

function keyOf(conversation: ConversationRef): string {
  return `${conversation.type}:${conversation.id}`;
}

function delay(): Promise<void> {
  return new Promise((resolve) => setTimeout(resolve, 300 + Math.random() * 300));
}

function serverError(status: number, code: ErrorCode): ApiError {
  return new ApiError("server", code, { status, code });
}

function lastOf(list: Message[] | undefined): Message | null {
  return list && list.length > 0 ? list[list.length - 1] : null;
}

function sortTime(conversation: Conversation): number {
  return conversation.last_message ? Date.parse(conversation.last_message.created_at) : -1;
}

function pageOf(list: Message[], query: MessagePageQuery, pageSize: number): MessagePage {
  const limit = Math.min(query.limit ?? pageSize, pageSize);
  const { after_seq: after, before_seq: before } = query;

  const items =
    after !== undefined
      ? list.filter((message) => message.seq > after).slice(0, limit)
      : list.filter((message) => before === undefined || message.seq < before).slice(-limit);

  const first = items[0];
  const last = items[items.length - 1];
  const hasOlder = Boolean(first && list.some((message) => message.seq < first.seq));
  const hasNewer = Boolean(last && list.some((message) => message.seq > last.seq));

  return {
    items: items.map((message) => ({ ...message })),
    has_older: hasOlder,
    next_before_seq: hasOlder ? first.seq : null,
    has_newer: hasNewer,
    next_after_seq: hasNewer ? last.seq : null,
  };
}

export function createMockApi(pageSize: number, realtime: MockRealtime): ChatApi {
  const me: User = {
    id: 1,
    email: "test@linkspace.lt",
    display_name: "Testas",
    created_at: minutesAgo(30 * 24 * 60),
  };
  const registeredEmails = new Map<string, string>([[TAKEN_EMAIL, "Užimtas"]]);
  const directConversations: DirectConversation[] = SEED_USERS.slice(0, 3).map((user, index) => ({
    id: index + 1,
    type: "direct",
    participant: user,
    created_at: minutesAgo(3000 - index * 1000),
  }));
  const channels: ChannelConversation[] = [
    { type: "channel", channel_id: 1, title: "bendras", created_at: minutesAgo(5000) },
    { type: "channel", channel_id: 2, title: "projektas", created_at: minutesAgo(4000) },
  ];
  const messages = new Map<string, Message[]>();
  let nextMessageId = 1;

  function sender(id: number): PublicUser {
    return id === me.id
      ? { id: me.id, display_name: me.display_name }
      : SEED_USERS.find((user) => user.id === id) ?? SEED_USERS[0];
  }

  function append(conversation: ConversationRef, message: Omit<Message, "id" | "seq">): Message {
    const list = messages.get(keyOf(conversation)) ?? [];
    const stored: Message = { ...message, id: nextMessageId++, seq: list.length + 1 };
    messages.set(keyOf(conversation), [...list, stored]);
    return stored;
  }

  function newMessage(
    conversation: ConversationRef,
    senderId: number,
    content: string | null,
    createdAt: string,
  ): Omit<Message, "id" | "seq"> {
    return {
      sender: sender(senderId),
      conversation_id: conversation.type === "direct" ? conversation.id : null,
      channel_id: conversation.type === "channel" ? conversation.id : null,
      content,
      is_edited: false,
      is_deleted: false,
      attachment: null,
      created_at: createdAt,
      edited_at: null,
      deleted_at: null,
    };
  }

  function seed(): void {
    for (const { conversation, messages: seedMessages } of SEED_MESSAGES) {
      for (const seedMessage of seedMessages) {
        const createdAt = minutesAgo(seedMessage.minutesAgo);
        const base = newMessage(conversation, seedMessage.senderId, seedMessage.content, createdAt);
        append(conversation, {
          ...base,
          content: seedMessage.deleted ? null : seedMessage.content,
          is_edited: Boolean(seedMessage.edited),
          is_deleted: Boolean(seedMessage.deleted),
          edited_at: seedMessage.edited ? createdAt : null,
          deleted_at: seedMessage.deleted ? createdAt : null,
        });
      }
    }
  }

  function findOwnMessage(messageId: number): Message {
    for (const list of messages.values()) {
      const message = list.find((candidate) => candidate.id === messageId);
      if (message && message.sender.id !== me.id) throw serverError(403, "FORBIDDEN");
      if (message) return message;
    }
    throw serverError(404, "NOT_FOUND");
  }

  function replaceMessage(updated: Message): Message {
    for (const [key, list] of messages) {
      if (list.some((message) => message.id === updated.id)) {
        messages.set(key, list.map((message) => (message.id === updated.id ? updated : message)));
      }
    }
    return { ...updated };
  }

  function conversationList(): Conversation[] {
    const direct = directConversations.map((conversation) => ({
      ...conversation,
      last_message: lastOf(messages.get(`direct:${conversation.id}`)),
    }));
    const channelItems = channels.map((channel) => ({
      ...channel,
      last_message: lastOf(messages.get(`channel:${channel.channel_id}`)),
    }));
    return [...direct, ...channelItems].sort((a, b) => sortTime(b) - sortTime(a));
  }

  function conversationItem(conversation: ConversationRef): Conversation | undefined {
    return conversationList().find((item) =>
      item.type === "direct"
        ? conversation.type === "direct" && item.id === conversation.id
        : conversation.type === "channel" && item.channel_id === conversation.id,
    );
  }

  function replySenderId(conversation: ConversationRef): number {
    const direct = directConversations.find((item) => item.id === conversation.id);
    if (conversation.type === "direct" && direct) return direct.participant.id;
    return SEED_USERS[Math.floor(Math.random() * SEED_USERS.length)].id;
  }

  function scheduleReply(conversation: ConversationRef): void {
    setTimeout(() => {
      const content = REPLIES[Math.floor(Math.random() * REPLIES.length)];
      const base = newMessage(conversation, replySenderId(conversation), content, new Date().toISOString());
      const reply = append(conversation, base);
      realtime.emit("MessageCreated", { ...reply });
      const item = conversationItem(conversation);
      if (item) realtime.emit("ConversationUpdated", item);
    }, REPLY_DELAY_MS);
  }

  function sendMessage(conversation: ConversationRef, body: SendMessageRequest): Message {
    const content = body.content?.trim() ?? "";
    if (content.includes(SIMULATED_FAILURE_TAG)) {
      throw new ApiError("network", SIMULATED_FAILURE_TAG);
    }
    if (!content && !body.file) {
      throw serverError(400, "VALIDATION_ERROR");
    }

    const existing = messages
      .get(keyOf(conversation))
      ?.find((message) => message.client_message_id === body.client_message_id);
    if (existing) {
      return { ...existing };
    }

    const base = newMessage(conversation, me.id, content, new Date().toISOString());
    const sent = append(conversation, { ...base, client_message_id: body.client_message_id });
    if (content.includes(SIMULATED_DISCONNECT_TAG)) {
      realtime.simulateDrop(SIMULATED_DISCONNECT_MS);
    }
    scheduleReply(conversation);
    return { ...sent };
  }

  function openDirect(userId: number): DirectConversation {
    if (userId === me.id) throw serverError(400, "VALIDATION_ERROR");
    const participant = SEED_USERS.find((user) => user.id === userId);
    if (!participant) throw serverError(404, "NOT_FOUND");

    const existing = directConversations.find((item) => item.participant.id === userId);
    if (existing) return existing;

    const created: DirectConversation = {
      id: directConversations.length + 1,
      type: "direct",
      participant,
      created_at: new Date().toISOString(),
    };
    directConversations.push(created);
    return created;
  }

  seed();

  return {
    async login({ email, password }) {
      await delay();
      if (password === WRONG_PASSWORD) throw serverError(401, "INVALID_CREDENTIALS");
      me.email = email.trim().toLowerCase();
      me.display_name = registeredEmails.get(me.email) ?? me.email.split("@")[0];
      return {
        access_token: "mock-token",
        token_type: "Bearer",
        expires_at: new Date(Date.now() + 24 * 60 * MINUTE).toISOString(),
        user: { ...me },
      };
    },
    async register({ email, display_name }) {
      await delay();
      const normalized = email.trim().toLowerCase();
      if (registeredEmails.has(normalized)) throw serverError(409, "EMAIL_TAKEN");
      registeredEmails.set(normalized, display_name.trim());
      return { ...me, email: normalized, display_name: display_name.trim() };
    },
    async logout() {
      await delay();
    },
    async getConversations() {
      await delay();
      return { items: conversationList() };
    },
    async searchUsers(query) {
      await delay();
      const needle = query.trim().toLowerCase();
      return {
        items: SEED_USERS.filter((user) => user.display_name.toLowerCase().includes(needle)),
      };
    },
    async createDirectConversation(userId) {
      await delay();
      return openDirect(userId);
    },
    async getMessages(conversation, query = {}) {
      await delay();
      return pageOf(messages.get(keyOf(conversation)) ?? [], query, pageSize);
    },
    async sendMessage(conversation, body) {
      await delay();
      return sendMessage(conversation, body);
    },
    async editMessage(messageId, content) {
      await delay();
      const message = findOwnMessage(messageId);
      if (message.is_deleted) throw serverError(409, "MESSAGE_DELETED");
      const editedAt = new Date().toISOString();
      return replaceMessage({ ...message, content: content.trim(), is_edited: true, edited_at: editedAt });
    },
    async deleteMessage(messageId) {
      await delay();
      const message = findOwnMessage(messageId);
      const deletedAt = new Date().toISOString();
      replaceMessage({ ...message, content: null, is_deleted: true, deleted_at: deletedAt });
    },
  };
}
