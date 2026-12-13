import { ConnectionStateHolder, type RealtimeClient } from "./realtimeClient";

const CONNECT_DELAY_MS = 300;

export function createMockRealtime(): RealtimeClient {
  const state = new ConnectionStateHolder();
  let wanted = false;

  return {
    start() {
      if (wanted) return;
      wanted = true;
      state.set("connecting");
      setTimeout(() => wanted && state.set("connected"), CONNECT_DELAY_MS);
    },
    stop() {
      wanted = false;
      state.set("idle");
    },
    getState: () => state.current,
    onStateChange: (handler) => state.stateListeners.add(handler),
    onReconnected: (handler) => state.reconnectedListeners.add(handler),
  };
}
