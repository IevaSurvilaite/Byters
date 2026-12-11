import type { Conversation } from "../api/types";
import { text } from "../translations";

const DAY_MS = 86400000;

function pad(value: number): string {
  return value.toString().padStart(2, "0");
}

function startOfDay(date: Date): number {
  return new Date(date.getFullYear(), date.getMonth(), date.getDate()).getTime();
}

function clockTime(date: Date): string {
  return `${pad(date.getHours())}:${pad(date.getMinutes())}`;
}

export function formatListTime(iso: string, now: Date = new Date()): string {
  const date = new Date(iso);
  if (Number.isNaN(date.getTime())) {
    return "";
  }

  const daysAgo = Math.round((startOfDay(now) - startOfDay(date)) / DAY_MS);
  if (daysAgo <= 0) {
    return clockTime(date);
  }
  if (daysAgo === 1) {
    return text.time.yesterday;
  }

  const monthDay = `${pad(date.getMonth() + 1)}-${pad(date.getDate())}`;
  return date.getFullYear() === now.getFullYear()
    ? monthDay
    : `${date.getFullYear()}-${monthDay}`;
}

export function formatMessageTime(iso: string, now: Date = new Date()): string {
  const date = new Date(iso);
  if (Number.isNaN(date.getTime())) {
    return "";
  }

  const time = clockTime(date);
  const day = formatListTime(iso, now);
  return day === time ? time : `${day} ${time}`;
}

export function conversationTitle(conversation: Conversation): string {
  return conversation.type === "direct"
    ? conversation.participant.display_name
    : text.conversations.channelTitle(conversation.title);
}

export function conversationKey(conversation: Conversation): string {
  return conversation.type === "direct"
    ? `direct:${conversation.id}`
    : `channel:${conversation.channel_id}`;
}

export function messagePreview(conversation: Conversation, currentUserId?: number): string {
  const message = conversation.last_message;
  if (!message) {
    return text.preview.noMessages;
  }
  if (message.is_deleted) {
    return text.preview.deleted;
  }

  const body =
    message.content?.trim() ||
    (message.attachment ? text.preview.attachment(message.attachment.file_name) : "");

  if (message.sender.id === currentUserId) {
    return text.preview.own(body);
  }
  return conversation.type === "channel"
    ? text.preview.fromSender(message.sender.display_name, body)
    : body;
}

export function sortConversations(items: Conversation[]): Conversation[] {
  const time = (conversation: Conversation) =>
    conversation.last_message ? Date.parse(conversation.last_message.created_at) : -Infinity;

  return [...items].sort((a, b) => time(b) - time(a));
}
