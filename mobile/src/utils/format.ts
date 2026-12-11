import type { Conversation, Message } from "../api/types";

function pad(value: number): string {
  return value.toString().padStart(2, "0");
}

function startOfDay(date: Date): number {
  return new Date(date.getFullYear(), date.getMonth(), date.getDate()).getTime();
}

export function formatListTime(iso: string, now: Date = new Date()): string {
  const date = new Date(iso);
  if (Number.isNaN(date.getTime())) {
    return "";
  }

  const dayDifference = Math.round((startOfDay(now) - startOfDay(date)) / 86400000);

  if (dayDifference <= 0) {
    return `${pad(date.getHours())}:${pad(date.getMinutes())}`;
  }
  if (dayDifference === 1) {
    return "vakar";
  }
  if (date.getFullYear() === now.getFullYear()) {
    return `${pad(date.getMonth() + 1)}-${pad(date.getDate())}`;
  }
  return `${date.getFullYear()}-${pad(date.getMonth() + 1)}-${pad(date.getDate())}`;
}

export function formatMessageTime(iso: string, now: Date = new Date()): string {
  const date = new Date(iso);
  if (Number.isNaN(date.getTime())) {
    return "";
  }

  const time = `${pad(date.getHours())}:${pad(date.getMinutes())}`;
  const day = formatListTime(iso, now);
  return day === time ? time : `${day} ${time}`;
}

export function conversationTitle(conversation: Conversation): string {
  return conversation.type === "direct"
    ? conversation.participant.display_name
    : `#${conversation.title}`;
}

export function conversationKey(conversation: Conversation): string {
  return conversation.type === "direct"
    ? `direct:${conversation.id}`
    : `channel:${conversation.channel_id}`;
}

export function messagePreview(
  message: Message | null | undefined,
  currentUserId: number | undefined,
  isChannel: boolean,
): string {
  if (!message) {
    return "Dar nėra žinučių";
  }
  if (message.is_deleted) {
    return "Žinutė ištrinta";
  }

  const text =
    message.content?.trim() ||
    (message.attachment ? `Failas: ${message.attachment.file_name}` : "");

  if (message.sender.id === currentUserId) {
    return `Tu: ${text}`;
  }
  if (isChannel) {
    return `${message.sender.display_name}: ${text}`;
  }
  return text;
}

export function sortConversations(items: Conversation[]): Conversation[] {
  const time = (conversation: Conversation) =>
    conversation.last_message ? Date.parse(conversation.last_message.created_at) : -Infinity;

  return [...items].sort((a, b) => time(b) - time(a));
}
