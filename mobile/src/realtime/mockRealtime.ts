import type { ChatHubEvents } from "../api/types";
import {
  ConnectionStateHolder,
  ListenerSet,
  type ChatEventName,
  type RealtimeClient,
} from "./realtimeClient";

const CONNECT_DELAY_MS = 300;

export interface MockRealtime extends RealtimeClient {
  emit<E extends ChatEventName>(event: E, ...args: Parameters<ChatHubEvents[E]>): void;
  simulateDrop(durationMs: number): void;
}

export function createMockRealtime(): MockRealtime {
  const state = new ConnectionStateHolder();
  const handlers = new Map<ChatEventName, ListenerSet<(...args: never[]) => void>>();
  let wanted = false;

  const listenersFor = (event: ChatEventName) => {
    const existing = handlers.get(event) ?? new ListenerSet();
    handlers.set(event, existing);
    return existing;
  };

  const connectLater = (delayMs: number) =>
    setTimeout(() => wanted && state.set("connected"), delayMs);

  return {
    start() {
      if (wanted) return;
      wanted = true;
      state.set("connecting");
      connectLater(CONNECT_DELAY_MS);
    },
    stop() {
      wanted = false;
      state.set("idle");
    },
    getState: () => state.current,
    on(event, handler) {
      return listenersFor(event).add(handler as (...args: never[]) => void);
    },
    onStateChange: (handler) => state.stateListeners.add(handler),
    onReconnected: (handler) => state.reconnectedListeners.add(handler),
    emit(event, ...args) {
      if (state.current === "connected") {
        listenersFor(event).notify(...(args as unknown as never[]));
      }
    },
    simulateDrop(durationMs) {
      if (state.current !== "connected") return;
      state.set("reconnecting");
      connectLater(durationMs);
    },
  };
}
