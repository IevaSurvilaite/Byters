import { HubConnectionBuilder, LogLevel, type HubConnection } from "@microsoft/signalr";
import { appConfig } from "../config";

export function createChatConnection(getAccessToken: () => string): HubConnection {
  return new HubConnectionBuilder()
    .withUrl(`${appConfig.apiBaseUrl}/hubs/chat`, { accessTokenFactory: getAccessToken })
    .withAutomaticReconnect()
    .configureLogging(LogLevel.Warning)
    .build();
}
