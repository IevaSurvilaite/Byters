/// <reference types="node" />
import { describe, it } from "node:test";
import assert from "node:assert/strict";
import type { ChatMessage, PublicUser } from "../api/types.ts";
import {
  belongsTo,
  lastSentSeq,
  mergeSent,
  pendingItem,
  sentItem,
  setPendingStatus,
} from "./chatState.ts";

const ana: PublicUser = { id: 7, display_name: "Ana" };

function message(id: number, seq: number, overrides: Partial<ChatMessage> = {}): ChatMessage {
  return {
    id,
    sender: ana,
    conversation_id: 1,
    channel_id: null,
    client_message_id: `client-${id}`,
    seq,
    content: `Žinutė ${id}`,
    is_edited: false,
    is_deleted: false,
    created_at: "2026-12-14T10:00:00Z",
    edited_at: null,
    deleted_at: null,
    ...overrides,
  };
}

describe("mergeSent", () => {
  it("keeps messages in seq order, whatever order they arrive in (NFR-4.3)", () => {
    const merged = mergeSent([sentItem(message(3, 3))], [message(1, 1), message(2, 2)]);
    assert.deepEqual(merged.map((item) => item.message.seq), [1, 2, 3]);
  });

  it("does not show a message twice when the HTTP answer and the SignalR event both arrive (FR-6.3)", () => {
    const once = mergeSent([], [message(1, 1)]);
    const twice = mergeSent(once, [message(1, 1)]);
    assert.equal(twice.length, 1);
  });

  it("replaces the pending item once the server confirms the same client_message_id", () => {
    const pending = pendingItem("client-5", "Labas", ana);
    const merged = mergeSent([pending], [message(5, 1)]);
    assert.equal(merged.length, 1);
    assert.equal(merged[0].status, "sent");
    assert.equal(merged[0].message.id, 5);
  });

  it("keeps a pending item that the server has not confirmed yet, after the sent ones", () => {
    const pending = pendingItem("client-9", "Dar keliauja", ana);
    const merged = mergeSent([pending], [message(1, 1)]);
    assert.deepEqual(merged.map((item) => item.status), ["sent", "sending"]);
  });

  it("applies an edit to the existing message (FR-4.3)", () => {
    const edited = message(1, 1, { content: "Pataisyta", is_edited: true });
    const merged = mergeSent([sentItem(message(1, 1))], [edited]);
    assert.equal(merged[0].message.content, "Pataisyta");
    assert.equal(merged[0].message.is_edited, true);
  });

  it("never brings a deleted message back when an older edit arrives late (BR-10, BR-11)", () => {
    const deleted = message(1, 1, { content: null, is_deleted: true });
    const lateEdit = message(1, 1, { content: "Pavėlavęs redagavimas", is_edited: true });
    const merged = mergeSent([sentItem(deleted)], [lateEdit]);
    assert.equal(merged[0].message.is_deleted, true);
    assert.equal(merged[0].message.content, null);
  });
});

describe("setPendingStatus", () => {
  it("marks only the matching pending item as failed and leaves sent messages alone", () => {
    const items = [sentItem(message(1, 1)), pendingItem("client-x", "Labas", ana)];
    const updated = setPendingStatus(items, "client-x", "failed");
    assert.deepEqual(updated.map((item) => item.status), ["sent", "failed"]);
  });
});

describe("lastSentSeq", () => {
  it("returns the highest confirmed seq and ignores pending items", () => {
    const items = [sentItem(message(1, 1)), sentItem(message(2, 4)), pendingItem("p", "x", ana)];
    assert.equal(lastSentSeq(items), 4);
  });

  it("returns 0 for an empty chat", () => {
    assert.equal(lastSentSeq([]), 0);
  });
});

describe("belongsTo", () => {
  it("does not mix a direct conversation and a channel that share the same ID", () => {
    const direct = message(1, 1, { conversation_id: 3, channel_id: null });
    assert.equal(belongsTo(direct, { type: "direct", id: 3 }), true);
    assert.equal(belongsTo(direct, { type: "channel", id: 3 }), false);
  });
});
