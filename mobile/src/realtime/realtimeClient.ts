import type { ChatHubEvents } from "../api/types";

export type ConnectionState = "idle" | "connecting" | "connected" | "reconnecting";
export type ChatEventName = keyof ChatHubEvents;
export type Unsubscribe = () => void;

export interface RealtimeClient {
  start(): void;
  stop(): void;
  getState(): ConnectionState;
  on<E extends ChatEventName>(event: E, handler: ChatHubEvents[E]): Unsubscribe;
  onStateChange(handler: (state: ConnectionState) => void): Unsubscribe;
  onReconnected(handler: () => void): Unsubscribe;
}

export class ListenerSet<T extends (...args: never[]) => void> {
  private readonly listeners = new Set<T>();

  add(listener: T): Unsubscribe {
    this.listeners.add(listener);
    return () => this.listeners.delete(listener);
  }

  notify(...args: Parameters<T>): void {
    this.listeners.forEach((listener) => listener(...args));
  }
}

export class ConnectionStateHolder {
  private state: ConnectionState = "idle";
  readonly stateListeners = new ListenerSet<(state: ConnectionState) => void>();
  readonly reconnectedListeners = new ListenerSet<() => void>();

  get current(): ConnectionState {
    return this.state;
  }

  set(next: ConnectionState): void {
    const wasInterrupted = this.state === "reconnecting";
    this.state = next;
    this.stateListeners.notify(next);
    if (wasInterrupted && next === "connected") {
      this.reconnectedListeners.notify();
    }
  }
}
