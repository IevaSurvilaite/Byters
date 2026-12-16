import { useEffect, useState } from "react";
import { Feather } from "@expo/vector-icons";
import * as DocumentPicker from "expo-document-picker";
import { File } from "expo-file-system";
import { Platform, Pressable, StyleSheet, Text, TextInput, View } from "react-native";
import { useSafeAreaInsets } from "react-native-safe-area-context";
import type { PickedFile } from "../api/types";
import { appConfig } from "../config";
import { attachmentIcon, formatFileSize, uploadFileName } from "../formatting/format";
import { text } from "../translations";
import { colors } from "../theme";

interface MessageComposerProps {
  /** Returns false when the message was not accepted, so the draft and file stay. */
  onSend: (message: string, file?: PickedFile) => boolean | Promise<boolean>;
  /** Text of the message being edited; the composer switches to edit mode while set. */
  editingText?: string;
  onCancelEdit: () => void;
}

/**
 * Phone: expo-file-system's picker, because in Expo Go the app may not read the copy
 * that expo-document-picker leaves in its cache ("Missing 'READ' permission").
 * The File it returns keeps the permission, so the upload reads it from there.
 */
async function pickNativeFile(): Promise<PickedFile | undefined> {
  const picked = await File.pickFileAsync();
  if (picked.canceled) return undefined;
  const chosen = picked.result;
  const mimeType = chosen.type || "application/octet-stream";
  return {
    uri: chosen.uri,
    name: uploadFileName(chosen.name, mimeType),
    size: chosen.size,
    mimeType,
    readBytes: () => chosen.bytes(),
  };
}

/** Opens the system file picker; undefined when the user cancels. */
async function pickFile(): Promise<PickedFile | undefined> {
  if (Platform.OS !== "web") return pickNativeFile();
  const result = await DocumentPicker.getDocumentAsync({ copyToCacheDirectory: true, multiple: false });
  const asset = result.canceled ? undefined : result.assets[0];
  if (!asset) return undefined;
  return {
    uri: asset.uri,
    name: asset.name,
    size: asset.size ?? asset.file?.size ?? 0,
    mimeType: asset.mimeType || "application/octet-stream",
    webFile: asset.file,
  };
}

export function MessageComposer({ onSend, editingText, onCancelEdit }: MessageComposerProps) {
  const insets = useSafeAreaInsets();
  const [draft, setDraft] = useState("");
  const [file, setFile] = useState<PickedFile>();
  const [fileError, setFileError] = useState<string>();
  const [isBusy, setIsBusy] = useState(false);
  const isEditing = editingText !== undefined;
  // A file can be sent without text (the server allows it), but an edit always needs text.
  const hasFile = !isEditing && file !== undefined;
  const canSend = (draft.trim().length > 0 || hasFile) && !isBusy;
  const showCounter = draft.length >= appConfig.messageCounterThreshold;

  useEffect(() => {
    setDraft(editingText ?? "");
  }, [editingText]);

  const handleAttach = async () => {
    setFileError(undefined);
    try {
      const picked = await pickFile();
      if (!picked) return;
      // Checked here too, so a 10 MB+ file is not uploaded only to be refused.
      if (picked.size > appConfig.attachmentMaxBytes) {
        setFileError(text.chat.fileTooLarge);
        return;
      }
      if (picked.size === 0) {
        setFileError(text.chat.fileEmpty);
        return;
      }
      setFile(picked);
    } catch {
      setFileError(text.chat.pickFailed);
    }
  };

  const handleSend = async () => {
    if (!canSend) return;
    setIsBusy(true);
    try {
      if (await onSend(draft, hasFile ? file : undefined)) {
        setDraft("");
        if (hasFile) setFile(undefined);
      }
    } finally {
      setIsBusy(false);
    }
  };

  return (
    <View style={[styles.container, { paddingBottom: Math.max(insets.bottom, 8) }]}>
      {hasFile && file && (
        <View style={styles.fileBar} accessibilityLabel={text.chat.attachmentLabel(file.name, formatFileSize(file.size))}>
          <Feather name={attachmentIcon(file.mimeType)} size={16} color={colors.primary} />
          <Text style={styles.fileName} numberOfLines={1}>
            {file.name}
          </Text>
          <Text style={styles.fileSize}>{formatFileSize(file.size)}</Text>
          <Pressable
            accessibilityRole="button"
            accessibilityLabel={text.chat.removeAttachment}
            onPress={() => setFile(undefined)}
            hitSlop={15}
          >
            <Feather name="x" size={18} color={colors.muted} />
          </Pressable>
        </View>
      )}
      {fileError && <Text style={styles.fileError}>{fileError}</Text>}
      {isEditing && (
        <View style={styles.editBar}>
          <Feather name="edit-2" size={14} color={colors.primary} />
          <Text style={styles.editText}>{text.chat.editing}</Text>
          <Pressable
            accessibilityRole="button"
            accessibilityLabel={text.chat.cancelEdit}
            onPress={onCancelEdit}
            hitSlop={15}
          >
            <Feather name="x" size={18} color={colors.muted} />
          </Pressable>
        </View>
      )}

      <View style={styles.inputRow}>
        {!isEditing && (
          <Pressable
            accessibilityRole="button"
            accessibilityLabel={text.chat.attach}
            disabled={isBusy}
            onPress={() => void handleAttach()}
            style={({ pressed }) => [styles.attachButton, pressed && styles.sendPressed]}
          >
            <Feather name="paperclip" size={22} color={colors.primary} />
          </Pressable>
        )}
        <View style={styles.inputColumn}>
          <TextInput
            value={draft}
            onChangeText={setDraft}
            placeholder={text.chat.inputPlaceholder}
            placeholderTextColor={colors.muted}
            multiline
            // In the browser a multiline field is a textarea that starts two rows high.
            numberOfLines={Platform.OS === "web" ? 1 : undefined}
            maxLength={appConfig.messageMaxLength}
            accessibilityLabel={text.chat.inputLabel}
            style={styles.input}
          />
          {showCounter && (
            <Text style={styles.counter}>{text.chat.counter(draft.length, appConfig.messageMaxLength)}</Text>
          )}
        </View>

        <Pressable
          accessibilityRole="button"
          accessibilityLabel={isEditing ? text.chat.save : text.chat.send}
          accessibilityState={{ disabled: !canSend }}
          disabled={!canSend}
          onPress={() => void handleSend()}
          style={({ pressed }) => [styles.sendButton, !canSend && styles.sendDisabled, pressed && styles.sendPressed]}
        >
          <Feather name={isEditing ? "check" : "send"} size={20} color={colors.onPrimary} />
        </Pressable>
      </View>
    </View>
  );
}

const styles = StyleSheet.create({
  container: {
    paddingHorizontal: 8,
    paddingTop: 8,
    borderTopWidth: StyleSheet.hairlineWidth,
    borderTopColor: colors.border,
    backgroundColor: colors.surface,
  },
  editBar: {
    flexDirection: "row",
    alignItems: "center",
    gap: 8,
    marginBottom: 8,
    paddingHorizontal: 8,
    paddingVertical: 6,
    backgroundColor: colors.badge,
  },
  fileBar: {
    flexDirection: "row",
    alignItems: "center",
    gap: 8,
    marginBottom: 8,
    paddingHorizontal: 8,
    paddingVertical: 6,
    backgroundColor: colors.badge,
  },
  fileName: {
    flex: 1,
    color: colors.onBadge,
    fontSize: 13,
    fontWeight: "600",
  },
  fileSize: {
    color: colors.muted,
    fontSize: 12,
  },
  fileError: {
    marginBottom: 8,
    paddingHorizontal: 8,
    color: colors.error,
    fontSize: 13,
  },
  attachButton: {
    width: 44,
    height: 48,
    alignItems: "center",
    justifyContent: "center",
    marginRight: 4,
  },
  editText: {
    flex: 1,
    color: colors.onBadge,
    fontSize: 13,
    fontWeight: "600",
  },
  inputRow: {
    flexDirection: "row",
    alignItems: "flex-end",
  },
  inputColumn: {
    flex: 1,
  },
  input: {
    height: Platform.OS === "web" ? 48 : undefined,
    minHeight: 48,
    maxHeight: 120,
    paddingHorizontal: 12,
    paddingVertical: 10,
    borderWidth: 1,
    borderColor: colors.inputBorder,
    color: colors.text,
    fontSize: 16,
    backgroundColor: colors.background,
  },
  counter: {
    marginTop: 2,
    marginRight: 4,
    alignSelf: "flex-end",
    color: colors.muted,
    fontSize: 12,
  },
  sendButton: {
    width: 48,
    height: 48,
    alignItems: "center",
    justifyContent: "center",
    marginLeft: 8,
    backgroundColor: colors.primary,
  },
  sendDisabled: {
    opacity: 0.4,
  },
  sendPressed: {
    opacity: 0.85,
  },
});
