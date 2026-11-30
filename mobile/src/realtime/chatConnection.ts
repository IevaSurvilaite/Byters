import {
  HubConnectionBuilder,
  LogLevel,
  type HubConnection,
} from "@microsoft/signalr";
import { getApiBaseUrl } from "../api/client";

export function createChatConnection(accessToken?: string): HubConnection {
  const options = accessToken
    ? { accessTokenFactory: () => accessToken }
    : {};

  return new HubConnectionBuilder()
    .withUrl(`${getApiBaseUrl()}/hubs/chat`, options)
    .withAutomaticReconnect()
    .configureLogging(LogLevel.Warning)
    .build();
}
