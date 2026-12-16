import type { ChatMessage, Conversation } from "../api/types";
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
 * Text, or the file name for a file sent without text. The server gives such a message
 * content null, so only is_deleted means it was deleted.
 */
function previewBody(message: ChatMessage): string {
  if (message.is_deleted) return text.preview.deleted;
  if (message.content?.trim()) return message.content;
  return text.preview.file(message.attachment?.file_name);
}

/** "512 B", "34 KB", "2,4 MB" (Lithuanian decimal comma). */
export function formatFileSize(bytes: number): string {
  if (bytes < 1024) return `${bytes} B`;
  if (bytes < 1024 * 1024) return `${Math.round(bytes / 1024)} KB`;
  const megabytes = bytes / (1024 * 1024);
  return `${megabytes.toFixed(megabytes < 10 ? 1 : 0).replace(".", ",")} MB`;
}

const EXTENSIONS: Record<string, string> = {
  "image/jpeg": "jpg",
  "image/png": "png",
  "image/gif": "gif",
  "image/webp": "webp",
  "image/heic": "heic",
  "video/mp4": "mp4",
  "video/quicktime": "mov",
  "audio/mpeg": "mp3",
  "application/pdf": "pdf",
  "application/zip": "zip",
  "text/plain": "txt",
};

/**
 * The name a file is uploaded with from the phone.
 * - Android's photo picker may give an ID like "image:1000045365" with no extension,
 *   so the extension is added from the MIME type; otherwise the download cannot be opened.
 * - expo/fetch percent-encodes the multipart filename and the server stores it as sent,
 *   so only characters that encoding leaves alone are kept ("š" → "s", space → "_").
 */
export function uploadFileName(name: string, mimeType: string): string {
  const ascii = name.normalize("NFD").replace(/[̀-ͯ]/g, "");
  const safe = ascii.replace(/[^A-Za-z0-9._-]+/g, "_").replace(/^[._]+/, "") || "failas";
  const extension = EXTENSIONS[mimeType.toLowerCase()];
  return extension && !/\.[A-Za-z0-9]{1,8}$/.test(safe) ? `${safe}.${extension}` : safe;
}

/** Feather icon for a file's MIME type. */
export function attachmentIcon(contentType: string): "image" | "film" | "music" | "file-text" | "archive" | "file" {
  const type = contentType.toLowerCase();
  if (type.startsWith("image/")) return "image";
  if (type.startsWith("video/")) return "film";
  if (type.startsWith("audio/")) return "music";
  if (type.startsWith("text/") || type === "application/pdf" || type.includes("document") || type.includes("msword")) {
    return "file-text";
  }
  if (type.includes("zip") || type.includes("compressed") || type.includes("tar")) return "archive";
  return "file";
}

/**
 * One-line preview of a conversation's newest message (FR-2.4):
 * "Jūs: …" for own messages, "Name: …" in channels, plain text in direct chats.
 */
export function messagePreview(conversation: Conversation, currentUserId: number | undefined): string {
  const message = conversation.last_message;
  if (!message) return text.preview.noMessages;

  const oneLine = previewBody(message).replace(/\s+/g, " ").trim();

  if (message.sender.id === currentUserId) return `${text.preview.you}: ${oneLine}`;
  if (conversation.type === "channel") return `${message.sender.display_name}: ${oneLine}`;
  return oneLine;
}
