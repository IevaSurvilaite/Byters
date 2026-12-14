import { HubConnectionBuilder, LogLevel, type HubConnection } from "@microsoft/signalr";
import type { ChatHubEvents } from "../api/types";
import { ConnectionStateHolder, type ChatEventName, type RealtimeClient } from "./realtimeClient";

const RETRY_DELAYS_MS = [0, 2000, 5000, 10000];
const MAX_RETRY_DELAY_MS = 15000;

export interface SignalRRealtimeOptions {
  hubUrl: string;
  getAccessToken: () => string | null;
}

function retryDelay(previousRetryCount: number): number {
  return RETRY_DELAYS_MS[previousRetryCount] ?? MAX_RETRY_DELAY_MS;
}

function buildConnection(options: SignalRRealtimeOptions): HubConnection {
  return new HubConnectionBuilder()
    .withUrl(options.hubUrl, { accessTokenFactory: () => options.getAccessToken() ?? "" })
    .withAutomaticReconnect({
      nextRetryDelayInMilliseconds: ({ previousRetryCount }) => retryDelay(previousRetryCount),
    })
    // A dropped connection (phone locked, Wi-Fi change) is expected and handled below:
    // the app shows the offline banner and reconnects. At Warning level SignalR also
    // logs it as an error, which opens the red error screen in development.
    .configureLogging(LogLevel.Critical)
    .build();
}

export function createSignalRRealtime(options: SignalRRealtimeOptions): RealtimeClient {
  const state = new ConnectionStateHolder();
  const connection = buildConnection(options);
  let wanted = false;
  let restartTimer: ReturnType<typeof setTimeout> | undefined;

  const scheduleStart = (attempt: number) => {
    restartTimer = setTimeout(() => void connect(attempt), retryDelay(attempt));
  };

  async function connect(attempt: number): Promise<void> {
    if (!wanted) return;
    state.set(attempt === 0 ? "connecting" : "reconnecting");
    try {
      await connection.start();
      state.set("connected");
    } catch {
      if (wanted) scheduleStart(attempt + 1);
    }
  }

  connection.onreconnecting(() => state.set("reconnecting"));
  connection.onreconnected(() => state.set("connected"));
  connection.onclose(() => {
    if (wanted) scheduleStart(1);
    else state.set("idle");
  });

  return {
    start() {
      if (wanted) return;
      wanted = true;
      void connect(0);
    },
    stop() {
      wanted = false;
      clearTimeout(restartTimer);
      void connection.stop();
      state.set("idle");
    },
    getState: () => state.current,
    on(event: ChatEventName, handler: ChatHubEvents[ChatEventName]) {
      connection.on(event, handler);
      return () => connection.off(event, handler);
    },
    onStateChange: (handler) => state.stateListeners.add(handler),
    onReconnected: (handler) => state.reconnectedListeners.add(handler),
  };
}
