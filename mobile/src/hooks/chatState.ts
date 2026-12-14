import type { ChatMessage, ConversationRef, PublicUser } from "../api/types";

export type DeliveryStatus = "sent" | "sending" | "failed";

/** A message on screen: either confirmed by the server or still on its way. */
export interface ChatItem {
  key: string;
  message: ChatMessage;
  status: DeliveryStatus;
}

export function sentItem(message: ChatMessage): ChatItem {
  return { key: `message:${message.id}`, message, status: "sent" };
}

/** Shown right away while the server has not answered yet. */
export function pendingItem(
  clientMessageId: string,
  content: string,
  sender: PublicUser,
): ChatItem {
  return {
    key: `pending:${clientMessageId}`,
    status: "sending",
    message: {
      id: -1,
      sender,
      conversation_id: null,
      channel_id: null,
      client_message_id: clientMessageId,
      seq: Number.MAX_SAFE_INTEGER,
      content,
      is_edited: false,
      is_deleted: false,
      created_at: new Date().toISOString(),
      edited_at: null,
      deleted_at: null,
    },
  };
}

/**
 * Adds or replaces messages by ID and keeps them in seq order.
 * A pending item disappears once its client_message_id arrives from the server,
 * so a message never shows twice (HTTP answer and SignalR event can come in any order).
 */
export function mergeSent(existing: ChatItem[], incoming: ChatMessage[]): ChatItem[] {
  const byId = new Map<number, ChatItem>();
  const pending: ChatItem[] = [];

  for (const item of existing) {
    if (item.status === "sent") {
      byId.set(item.message.id, item);
    } else {
      pending.push(item);
    }
  }

  const deliveredClientIds = new Set<string>();
  for (const message of incoming) {
    const current = byId.get(message.id)?.message;
    // A deleted message never comes back (BR-10), even if an older edit event arrives late.
    if (!current?.is_deleted || message.is_deleted) {
      byId.set(message.id, sentItem(message));
    }
    deliveredClientIds.add(message.client_message_id);
  }

  const sent = [...byId.values()].sort((a, b) => a.message.seq - b.message.seq);
  const stillPending = pending.filter((item) => !deliveredClientIds.has(item.message.client_message_id));

  return [...sent, ...stillPending];
}

export function setPendingStatus(
  items: ChatItem[],
  clientMessageId: string,
  status: DeliveryStatus,
): ChatItem[] {
  return items.map((item) =>
    item.status !== "sent" && item.message.client_message_id === clientMessageId
      ? { ...item, status }
      : item,
  );
}

export function lastSentSeq(items: ChatItem[]): number {
  return items.reduce(
    (max, item) => (item.status === "sent" ? Math.max(max, item.message.seq) : max),
    0,
  );
}

export function belongsTo(message: ChatMessage, conversation: ConversationRef): boolean {
  return conversation.type === "direct"
    ? message.conversation_id === conversation.id
    : message.channel_id === conversation.id;
}
