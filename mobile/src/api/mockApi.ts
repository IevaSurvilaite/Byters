import { ApiError } from "./apiError";
import type { ChatApi } from "./chatApi";
import type {
  ChannelConversation,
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

const OTHER_USERS: PublicUser[] = [
  { id: 2, display_name: "Ana Petraitė" },
  { id: 3, display_name: "Jonas Kazlauskas" },
  { id: 4, display_name: "Rūta Jankauskienė" },
];

function minutesAgo(minutes: number): string {
  return new Date(Date.now() - minutes * MINUTE).toISOString();
}

function delay(): Promise<void> {
  return new Promise((resolve) => setTimeout(resolve, 300 + Math.random() * 300));
}

function serverError(status: number, code: ErrorCode): ApiError {
  return new ApiError("server", code, { status, code });
}

/** Offline stand-in for the server, with the same rules as the real endpoints. */
export function createMockApi(): ChatApi {
  const me: User = {
    id: 1,
    email: "test@linkspace.lt",
    display_name: "Testas",
    created_at: minutesAgo(30 * 24 * 60),
  };
  const registeredEmails = new Map<string, string>([[TAKEN_EMAIL, "Užimtas"]]);
  const directConversations: DirectConversation[] = OTHER_USERS.slice(0, 2).map((user, index) => ({
    id: index + 1,
    type: "direct",
    participant: user,
    last_message: null,
    created_at: minutesAgo(3000 - index * 1000),
  }));
  const channels: ChannelConversation[] = [
    { type: "channel", channel_id: 1, title: "bendras", last_message: null, created_at: minutesAgo(5000) },
  ];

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
      const items = [...directConversations, ...channels].sort(
        (a, b) => Date.parse(b.created_at) - Date.parse(a.created_at),
      );
      return { items, next_cursor: null };
    },
    async createDirectConversation(userId) {
      await delay();
      return openDirect(userId);
    },
  };
}
