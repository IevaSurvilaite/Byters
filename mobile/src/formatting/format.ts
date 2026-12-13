import type { Conversation } from "../api/types";
import { text } from "../translations";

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
