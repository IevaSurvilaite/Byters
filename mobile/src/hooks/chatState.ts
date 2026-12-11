import type { Message, PublicUser } from "../api/types";

export type DeliveryStatus = "sent" | "sending" | "failed";

export interface ChatItem {
  key: string;
  message: Message;
  status: DeliveryStatus;
}

export function sentItem(message: Message): ChatItem {
  return { key: `message:${message.id}`, message, status: "sent" };
}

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
      client_message_id: clientMessageId,
      seq: Number.MAX_SAFE_INTEGER,
      content,
      is_edited: false,
      is_deleted: false,
      attachment: null,
      created_at: new Date().toISOString(),
    },
  };
}

export function mergeSent(existing: ChatItem[], incoming: Message[]): ChatItem[] {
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
    byId.set(message.id, sentItem(message));
    if (message.client_message_id) {
      deliveredClientIds.add(message.client_message_id);
    }
  }

  const sent = [...byId.values()].sort((a, b) => a.message.seq - b.message.seq);
  const stillPending = pending.filter(
    (item) => !deliveredClientIds.has(item.message.client_message_id ?? ""),
  );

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

export function belongsTo(message: Message, conversation: { type: string; id: number }): boolean {
  return conversation.type === "direct"
    ? message.conversation_id === conversation.id
    : message.channel_id === conversation.id;
}
