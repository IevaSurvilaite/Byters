import { useEffect, useState } from "react";
import { Feather } from "@expo/vector-icons";
import { Platform, Pressable, StyleSheet, Text, TextInput, View } from "react-native";
import { useSafeAreaInsets } from "react-native-safe-area-context";
import { appConfig } from "../config";
import { text } from "../translations";
import { colors } from "../theme";

interface MessageComposerProps {
  /** Returns false when the text was not accepted, so the draft stays. */
  onSend: (message: string) => boolean | Promise<boolean>;
  /** Text of the message being edited; the composer switches to edit mode while set. */
  editingText?: string;
  onCancelEdit: () => void;
}

export function MessageComposer({ onSend, editingText, onCancelEdit }: MessageComposerProps) {
  const insets = useSafeAreaInsets();
  const [draft, setDraft] = useState("");
  const [isBusy, setIsBusy] = useState(false);
  const isEditing = editingText !== undefined;
  const canSend = draft.trim().length > 0 && !isBusy;
  const showCounter = draft.length >= appConfig.messageCounterThreshold;

  useEffect(() => {
    setDraft(editingText ?? "");
  }, [editingText]);

  const handleSend = async () => {
    if (!canSend) return;
    setIsBusy(true);
    try {
      if (await onSend(draft)) setDraft("");
    } finally {
      setIsBusy(false);
    }
  };

  return (
    <View style={[styles.container, { paddingBottom: Math.max(insets.bottom, 8) }]}>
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
