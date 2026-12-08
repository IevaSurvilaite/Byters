import { ApiError } from "./apiError";
import type { ChatApi, ConversationRef } from "./chatApi";
import type {
  ChannelConversation,
  Conversation,
  DirectConversation,
  Message,
  MessagePage,
  PublicUser,
  User,
} from "./types";

const PAGE_SIZE = 30;
const MINUTE = 60 * 1000;

const me: User = {
  id: 1,
  email: "test@linkspace.lt",
  display_name: "Testas",
  created_at: new Date(Date.now() - 30 * 24 * 60 * MINUTE).toISOString(),
};

const users: PublicUser[] = [
  { id: 2, display_name: "Ana Petraitė" },
  { id: 3, display_name: "Jonas Kazlauskas" },
  { id: 4, display_name: "Rūta Jankauskienė" },
  { id: 5, display_name: "Mantas Vaitkus" },
];

const registeredEmails = new Map<string, string>([["uzimtas@test.lt", "Užimtas"]]);

const directConversations: DirectConversation[] = [
  { id: 1, type: "direct", participant: users[0], created_at: minutesAgo(3000) },
  { id: 2, type: "direct", participant: users[1], created_at: minutesAgo(2000) },
  { id: 3, type: "direct", participant: users[2], created_at: minutesAgo(60) },
];

const channels: ChannelConversation[] = [
  { type: "channel", channel_id: 1, title: "bendras", created_at: minutesAgo(5000) },
  { type: "channel", channel_id: 2, title: "projektas", created_at: minutesAgo(4000) },
];

const messagesByConversation = new Map<string, Message[]>();
let nextMessageId = 1;

function minutesAgo(minutes: number): string {
  return new Date(Date.now() - minutes * MINUTE).toISOString();
}

function keyOf(conversation: ConversationRef): string {
  return `${conversation.type}:${conversation.id}`;
}

function senderById(id: number): PublicUser {
  if (id === me.id) {
    return { id: me.id, display_name: me.display_name };
  }
  return users.find((user) => user.id === id) ?? users[0];
}

function addSeedMessage(
  conversation: ConversationRef,
  senderId: number,
  content: string,
  minutes: number,
  flags: { edited?: boolean; deleted?: boolean } = {},
): void {
  const key = keyOf(conversation);
  const list = messagesByConversation.get(key) ?? [];
  const createdAt = minutesAgo(minutes);

  list.push({
    id: nextMessageId++,
    sender: senderById(senderId),
    conversation_id: conversation.type === "direct" ? conversation.id : null,
    channel_id: conversation.type === "channel" ? conversation.id : null,
    seq: list.length + 1,
    content: flags.deleted ? null : content,
    is_edited: Boolean(flags.edited),
    is_deleted: Boolean(flags.deleted),
    attachment: null,
    created_at: createdAt,
    edited_at: flags.edited ? createdAt : null,
    deleted_at: flags.deleted ? createdAt : null,
  });
  messagesByConversation.set(key, list);
}

function seed(): void {
  const ana: ConversationRef = { type: "direct", id: 1 };
  addSeedMessage(ana, 2, "Labas! Ar jau matei naują dizainą?", 180);
  addSeedMessage(ana, me.id, "Labas, dar ne. Kur jį rasti?", 175);
  addSeedMessage(ana, 2, "Įkėliau į bendrą aplanką.", 170, { edited: true });
  addSeedMessage(ana, me.id, "Šita žinutė bus ištrinta", 160, { deleted: true });
  addSeedMessage(ana, me.id, "Radau, atrodo gerai!", 30);
  addSeedMessage(ana, 2, "Super, tada rytoj aptarsim.", 12);

  const jonas: ConversationRef = { type: "direct", id: 2 };
  addSeedMessage(jonas, 3, "Ar susitikimas vis dar 14:00?", 1500);
  addSeedMessage(jonas, me.id, "Taip, iki pasimatymo.", 1490);

  const general: ConversationRef = { type: "channel", id: 1 };
  const senders = [2, 3, 4, 5, me.id];
  for (let index = 1; index <= 45; index += 1) {
    addSeedMessage(
      general,
      senders[index % senders.length],
      `Kanalo žinutė nr. ${index}`,
      (46 - index) * 20,
    );
  }

  const project: ConversationRef = { type: "channel", id: 2 };
  addSeedMessage(project, 4, "Sveiki visi, čia projekto kanalas.", 3900);
}

seed();

function delay(): Promise<void> {
  return new Promise((resolve) => setTimeout(resolve, 300 + Math.random() * 300));
}

function lastMessageOf(conversation: ConversationRef): Message | null {
  const list = messagesByConversation.get(keyOf(conversation)) ?? [];
  return list.length > 0 ? list[list.length - 1] : null;
}

function findMessage(messageId: number): Message | undefined {
  for (const list of messagesByConversation.values()) {
    const message = list.find((candidate) => candidate.id === messageId);
    if (message) {
      return message;
    }
  }
  return undefined;
}

function sortTime(conversation: Conversation): number {
  return conversation.last_message ? Date.parse(conversation.last_message.created_at) : -1;
}

function serverError(status: number, code: ApiError["code"], message: string): ApiError {
  return new ApiError("server", message, { status, code });
}

export const mockApi: ChatApi = {
  async login({ email, password }) {
    await delay();
    if (password === "neteisingas") {
      throw serverError(401, "INVALID_CREDENTIALS", "Neteisingi prisijungimo duomenys.");
    }

    const normalizedEmail = email.trim().toLowerCase();
    me.email = normalizedEmail;
    me.display_name =
      registeredEmails.get(normalizedEmail) ?? normalizedEmail.split("@")[0] ?? "Testas";

    return {
      access_token: "mock-token",
      token_type: "Bearer",
      expires_at: new Date(Date.now() + 24 * 60 * MINUTE).toISOString(),
      user: { ...me },
    };
  },

  async register({ email, display_name }) {
    await delay();
    const normalizedEmail = email.trim().toLowerCase();
    if (registeredEmails.has(normalizedEmail)) {
      throw serverError(409, "EMAIL_TAKEN", "El. paštas jau užregistruotas.");
    }

    registeredEmails.set(normalizedEmail, display_name.trim());
    return {
      id: me.id,
      email: normalizedEmail,
      display_name: display_name.trim(),
      created_at: new Date().toISOString(),
    };
  },

  async logout() {
    await delay();
  },

  async getConversations() {
    await delay();
    const items: Conversation[] = [
      ...directConversations.map((conversation) => ({
        ...conversation,
        last_message: lastMessageOf({ type: "direct", id: conversation.id }),
      })),
      ...channels.map((channel) => ({
        ...channel,
        last_message: lastMessageOf({ type: "channel", id: channel.channel_id }),
      })),
    ];

    items.sort((a, b) => sortTime(b) - sortTime(a));
    return { items };
  },

  async searchUsers(query) {
    await delay();
    const needle = query.trim().toLowerCase();
    return {
      items: users.filter((user) => user.display_name.toLowerCase().includes(needle)),
    };
  },

  async createDirectConversation(userId) {
    await delay();
    if (userId === me.id) {
      throw serverError(400, "VALIDATION_ERROR", "Negalima pradėti pokalbio su savimi.");
    }

    const participant = users.find((user) => user.id === userId);
    if (!participant) {
      throw serverError(404, "NOT_FOUND", "Naudotojas nerastas.");
    }

    const existing = directConversations.find(
      (conversation) => conversation.participant.id === userId,
    );
    if (existing) {
      return existing;
    }

    const created: DirectConversation = {
      id: directConversations.length + 1,
      type: "direct",
      participant,
      created_at: new Date().toISOString(),
    };
    directConversations.push(created);
    return created;
  },

  async getMessages(conversation, query = {}) {
    await delay();
    const list = messagesByConversation.get(keyOf(conversation)) ?? [];
    const limit = Math.min(query.limit ?? PAGE_SIZE, PAGE_SIZE);

    let items: Message[];
    if (query.after_seq !== undefined) {
      items = list.filter((message) => message.seq > query.after_seq!).slice(0, limit);
    } else {
      const older =
        query.before_seq !== undefined
          ? list.filter((message) => message.seq < query.before_seq!)
          : list;
      items = older.slice(Math.max(0, older.length - limit));
    }

    const first = items[0];
    const last = items[items.length - 1];
    const hasOlder = first ? list.some((message) => message.seq < first.seq) : false;
    const hasNewer = last ? list.some((message) => message.seq > last.seq) : false;

    const page: MessagePage = {
      items: items.map((message) => ({ ...message })),
      has_older: hasOlder,
      next_before_seq: hasOlder && first ? first.seq : null,
      has_newer: hasNewer,
      next_after_seq: hasNewer && last ? last.seq : null,
    };
    return page;
  },

  async sendMessage(conversation, body) {
    await delay();
    const content = body.content?.trim() ?? "";

    if (content.includes("#klaida")) {
      throw new ApiError("network", "Simulated network failure.");
    }
    if (!content && !body.file) {
      throw serverError(400, "VALIDATION_ERROR", "Žinutė negali būti tuščia.");
    }

    const key = keyOf(conversation);
    const list = messagesByConversation.get(key) ?? [];
    const duplicate = list.find(
      (message) => message.client_message_id === body.client_message_id,
    );
    if (duplicate) {
      return { ...duplicate };
    }

    const message: Message = {
      id: nextMessageId++,
      sender: { id: me.id, display_name: me.display_name },
      conversation_id: conversation.type === "direct" ? conversation.id : null,
      channel_id: conversation.type === "channel" ? conversation.id : null,
      client_message_id: body.client_message_id,
      seq: list.length + 1,
      content,
      is_edited: false,
      is_deleted: false,
      attachment: null,
      created_at: new Date().toISOString(),
      edited_at: null,
      deleted_at: null,
    };
    list.push(message);
    messagesByConversation.set(key, list);
    return { ...message };
  },

  async editMessage(messageId, content) {
    await delay();
    const message = findMessage(messageId);
    if (!message) {
      throw serverError(404, "NOT_FOUND", "Žinutė nerasta.");
    }
    if (message.sender.id !== me.id) {
      throw serverError(403, "FORBIDDEN", "Galima redaguoti tik savo žinutes.");
    }
    if (message.is_deleted) {
      throw serverError(409, "MESSAGE_DELETED", "Ištrintos žinutės redaguoti negalima.");
    }

    message.content = content.trim();
    message.is_edited = true;
    message.edited_at = new Date().toISOString();
    return { ...message };
  },

  async deleteMessage(messageId) {
    await delay();
    const message = findMessage(messageId);
    if (!message) {
      throw serverError(404, "NOT_FOUND", "Žinutė nerasta.");
    }
    if (message.sender.id !== me.id) {
      throw serverError(403, "FORBIDDEN", "Galima ištrinti tik savo žinutes.");
    }

    message.content = null;
    message.is_deleted = true;
    message.deleted_at = new Date().toISOString();
  },
};
