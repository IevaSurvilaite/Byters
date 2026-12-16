/// <reference types="node" />
import { describe, it } from "node:test";
import assert from "node:assert/strict";
import type { ChatMessage, Conversation, PublicUser } from "../api/types.ts";
import { formatFileSize, messagePreview, uploadFileName } from "./format.ts";

const me: PublicUser = { id: 1, display_name: "Ana" };
const bob: PublicUser = { id: 2, display_name: "Bob" };

function message(sender: PublicUser, content: string | null, isDeleted = false): ChatMessage {
  return {
    id: 10,
    sender,
    conversation_id: 1,
    channel_id: null,
    client_message_id: "c1",
    seq: 1,
    content,
    is_edited: false,
    is_deleted: isDeleted,
    created_at: "2026-12-14T10:00:00Z",
    edited_at: null,
    deleted_at: isDeleted ? "2026-12-14T10:01:00Z" : null,
  };
}

function direct(last: ChatMessage | null): Conversation {
  return { type: "direct", id: 1, participant: bob, last_message: last, created_at: "2026-12-14T09:00:00Z" } as Conversation;
}

function channel(last: ChatMessage | null): Conversation {
  return { type: "channel", channel_id: 3, title: "Projektas", last_message: last, created_at: "2026-12-14T09:00:00Z" } as Conversation;
}

describe("messagePreview (FR-2.4)", () => {
  it("says there are no messages yet", () => {
    assert.equal(messagePreview(direct(null), me.id), "Žinučių dar nėra");
  });

  it("shows the text of the other person's direct message", () => {
    assert.equal(messagePreview(direct(message(bob, "Labas")), me.id), "Labas");
  });

  it("marks own messages", () => {
    assert.equal(messagePreview(direct(message(me, "Sveiki")), me.id), "Jūs: Sveiki");
  });

  it("names the sender in channels", () => {
    assert.equal(messagePreview(channel(message(bob, "Susitinkam")), me.id), "Bob: Susitinkam");
  });

  it("shows deleted messages without their text", () => {
    assert.equal(messagePreview(direct(message(bob, null, true)), me.id), "Žinutė ištrinta");
  });

  it("keeps multi-line messages on one line", () => {
    assert.equal(messagePreview(direct(message(bob, "a\n\n b")), me.id), "a b");
  });

  it("shows the file name for a file sent without text, not 'deleted'", () => {
    const withFile: ChatMessage = {
      ...message(bob, null),
      attachment: {
        id: 5,
        file_name: "ataskaita.pdf",
        size_bytes: 2048,
        content_type: "application/pdf",
        download_url: "/api/v1/files/5/download",
        created_at: "2026-12-14T10:00:00Z",
      },
    };
    assert.equal(messagePreview(direct(withFile), me.id), "Failas: ataskaita.pdf");
  });

  it("says 'Failas' when the list has no file details", () => {
    assert.equal(messagePreview(direct(message(me, null)), me.id), "Jūs: Failas");
  });
});

describe("uploadFileName", () => {
  it("adds the extension when Android gives only a picker ID", () => {
    assert.equal(uploadFileName("image:1000045365", "image/gif"), "image_1000045365.gif");
  });

  it("keeps a name that already has an extension", () => {
    assert.equal(uploadFileName("Screenshot_2026.jpg", "image/jpeg"), "Screenshot_2026.jpg");
  });

  it("removes Lithuanian letters and spaces, which expo/fetch would percent-encode", () => {
    assert.equal(uploadFileName("Ataskaita šiandien.pdf", "application/pdf"), "Ataskaita_siandien.pdf");
  });

  it("leaves an unknown type without an extension", () => {
    assert.equal(uploadFileName("duomenys", "application/octet-stream"), "duomenys");
  });
});

describe("formatFileSize", () => {
  it("uses B, KB and MB with a decimal comma", () => {
    assert.equal(formatFileSize(512), "512 B");
    assert.equal(formatFileSize(34 * 1024), "34 KB");
    assert.equal(formatFileSize(2.4 * 1024 * 1024), "2,4 MB");
    assert.equal(formatFileSize(10 * 1024 * 1024), "10 MB");
  });
});
