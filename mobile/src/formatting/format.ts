import type { Conversation } from "../api/types";
import { text } from "../translations/index.ts";

const DAY_MS = 86400000;

function pad(value: number): string {
  return value.toString().padStart(2, "0");
}

function startOfDay(date: Date): number {
  return new Date(date.getFullYear(), date.getMonth(), date.getDate()).getTime();
}

/** Today: "14:05"; yesterday: "Vakar 14:05"; older: "12-03 14:05" (year added if not this year). */
export function formatMessageTime(iso: string, now: Date = new Date()): string {
  const date = new Date(iso);
  if (Number.isNaN(date.getTime())) {
    return "";
  }

  const time = `${pad(date.getHours())}:${pad(date.getMinutes())}`;
  const daysAgo = Math.round((startOfDay(now) - startOfDay(date)) / DAY_MS);
  if (daysAgo <= 0) return time;
  if (daysAgo === 1) return `${text.time.yesterday} ${time}`;

  const monthDay = `${pad(date.getMonth() + 1)}-${pad(date.getDate())}`;
  const day = date.getFullYear() === now.getFullYear() ? monthDay : `${date.getFullYear()}-${monthDay}`;
  return `${day} ${time}`;
}

export function conversationTitle(conversation: Conversation): string {
  return conversation.type === "direct"
    ? conversation.participant.display_name
    : text.conversations.channelTitle(conversation.title);
}

/** Direct and channel IDs may overlap, so the key includes the type. */
export function conversationKey(conversation: Conversation): string {
  return conversation.type === "direct"
    ? `direct:${conversation.id}`
    : `channel:${conversation.channel_id}`;
}

/**
 * One-line preview of a conversation's newest message (FR-2.4):
 * "Jūs: …" for own messages, "Name: …" in channels, plain text in direct chats.
 */
export function messagePreview(conversation: Conversation, currentUserId: number | undefined): string {
  const message = conversation.last_message;
  if (!message) return text.preview.noMessages;

  const body = message.is_deleted || message.content === null ? text.preview.deleted : message.content;
  const oneLine = body.replace(/\s+/g, " ").trim();

  if (message.sender.id === currentUserId) return `${text.preview.you}: ${oneLine}`;
  if (conversation.type === "channel") return `${message.sender.display_name}: ${oneLine}`;
  return oneLine;
}
