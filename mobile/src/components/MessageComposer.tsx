import { useState } from "react";
import { Pressable, StyleSheet, Text, TextInput, View } from "react-native";
import { useSafeAreaInsets } from "react-native-safe-area-context";
import { appConfig } from "../config";
import { text } from "../translations";
import { colors } from "../theme";

interface MessageComposerProps {
  onSend: (message: string) => boolean;
}

export function MessageComposer({ onSend }: MessageComposerProps) {
  const insets = useSafeAreaInsets();
  const [draft, setDraft] = useState("");
  const canSend = draft.trim().length > 0;
  const showCounter = draft.length >= appConfig.messageCounterThreshold;

  const handleSend = () => {
    if (canSend && onSend(draft)) {
      setDraft("");
    }
  };

  return (
    <View style={[styles.container, { paddingBottom: Math.max(insets.bottom, 8) }]}>
      <View style={styles.inputColumn}>
        <TextInput
          value={draft}
          onChangeText={setDraft}
          placeholder={text.chat.inputPlaceholder}
          placeholderTextColor={colors.muted}
          multiline
          maxLength={appConfig.messageMaxLength}
          accessibilityLabel={text.chat.inputLabel}
          style={styles.input}
        />
        {showCounter && (
          <Text style={styles.counter}>
            {text.chat.counter(draft.length, appConfig.messageMaxLength)}
          </Text>
        )}
      </View>

      <Pressable
        accessibilityRole="button"
        accessibilityLabel={text.chat.send}
        accessibilityState={{ disabled: !canSend }}
        disabled={!canSend}
        onPress={handleSend}
        style={({ pressed }) => [
          styles.sendButton,
          !canSend && styles.sendDisabled,
          pressed && styles.sendPressed,
        ]}
      >
        <Text style={styles.sendText}>{text.chat.send}</Text>
      </Pressable>
    </View>
  );
}

const styles = StyleSheet.create({
  container: {
    flexDirection: "row",
    alignItems: "flex-end",
    paddingHorizontal: 8,
    paddingTop: 8,
    borderTopWidth: StyleSheet.hairlineWidth,
    borderTopColor: colors.border,
    backgroundColor: colors.surface,
  },
  inputColumn: {
    flex: 1,
  },
  input: {
    minHeight: 44,
    maxHeight: 120,
    paddingHorizontal: 12,
    paddingVertical: 10,
    borderWidth: 1,
    borderColor: colors.border,
    borderRadius: 22,
    color: colors.text,
    fontSize: 16,
    backgroundColor: colors.background,
  },
  counter: {
    marginTop: 2,
    marginRight: 12,
    alignSelf: "flex-end",
    color: colors.muted,
    fontSize: 12,
  },
  sendButton: {
    minHeight: 44,
    minWidth: 64,
    alignItems: "center",
    justifyContent: "center",
    marginLeft: 8,
    paddingHorizontal: 14,
    borderRadius: 22,
    backgroundColor: colors.primary,
  },
  sendDisabled: {
    opacity: 0.5,
  },
  sendPressed: {
    opacity: 0.85,
  },
  sendText: {
    color: colors.onPrimary,
    fontSize: 15,
    fontWeight: "600",
  },
});
