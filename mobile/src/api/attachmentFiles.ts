import { Platform } from "react-native";
import { Directory, File, Paths } from "expo-file-system";
import * as Sharing from "expo-sharing";
import { ApiError } from "./apiError";
import type { FileAttachment, PickedFile } from "./types";

/**
 * Adds the picked file to the message form. The browser needs the real File object.
 * On the phone Expo replaces fetch with expo/fetch, which rejects React Native's
 * { uri, name, type } parts ("Unsupported FormDataPart implementation"); it reads any
 * part that has bytes(), so the file is read when the request is sent, through the
 * picker's read permission (readBytes).
 */
export function appendFile(form: FormData, file: PickedFile): void {
  if (Platform.OS === "web" && file.webFile) {
    form.append("file", file.webFile, file.name);
    return;
  }
  const part = {
    name: file.name,
    type: file.mimeType,
    bytes: file.readBytes ?? (() => new File(file.uri).bytes()),
  };
  form.append("file", part as unknown as Blob);
}

/** A name that is safe as one file name on the phone (no folders, no odd characters). */
function safeFileName(name: string): string {
  const cleaned = name.replace(/[\\/:*?"<>|\u0000-\u001f]/g, "_").trim();
  return cleaned || "failas";
}

/**
 * Downloads with the bearer token, since download_url is not a public link.
 * Phone: saves it to the app cache and opens the share sheet (open, save, send on).
 * Browser: saves it through a temporary link.
 */
export async function downloadAndOpen(
  url: string,
  token: string | null,
  attachment: FileAttachment,
): Promise<void> {
  const headers: Record<string, string> = token ? { Authorization: `Bearer ${token}` } : {};

  if (Platform.OS === "web") {
    const response = await fetch(url, { headers });
    if (!response.ok) {
      throw new ApiError("server", `HTTP ${response.status}`, { status: response.status });
    }
    const objectUrl = URL.createObjectURL(await response.blob());
    const link = document.createElement("a");
    link.href = objectUrl;
    link.download = attachment.file_name;
    document.body.appendChild(link);
    link.click();
    link.remove();
    // Give the browser time to start the download before the URL is released.
    setTimeout(() => URL.revokeObjectURL(objectUrl), 10_000);
    return;
  }

  // One folder per attachment keeps the original file name without clashes.
  const folder = new Directory(Paths.cache, "attachments", String(attachment.id));
  folder.create({ intermediates: true, idempotent: true });
  const target = new File(folder, safeFileName(attachment.file_name));

  // Always downloaded again, so the server checks access every time (a removed member gets nothing).
  let saved: File;
  try {
    saved = await File.downloadFileAsync(url, target, { headers, idempotent: true });
  } catch (error) {
    throw new ApiError("network", error instanceof Error ? error.message : "Download failed.");
  }

  if (!(await Sharing.isAvailableAsync())) {
    throw new ApiError("server", "Sharing is not available on this device.");
  }
  await Sharing.shareAsync(saved.uri, { mimeType: attachment.content_type, dialogTitle: attachment.file_name });
}
