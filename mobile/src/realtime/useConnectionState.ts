import { useEffect, useState } from "react";
import { useRealtime } from "../auth/AuthContext";
import type { ConnectionState } from "./realtimeClient";

export function useConnectionState(): ConnectionState {
  const realtime = useRealtime();
  const [state, setState] = useState(realtime.getState());

  useEffect(() => {
    setState(realtime.getState());
    return realtime.onStateChange(setState);
  }, [realtime]);

  return state;
}
