import { useState } from "react";
import { Feather } from "@expo/vector-icons";
import { ActivityIndicator, Pressable, StyleSheet, Text, View } from "react-native";
import type { FileAttachment } from "../api/types";
import { attachmentIcon, formatFileSize } from "../formatting/format";
import { text } from "../translations";
import { colors } from "../theme";

interface AttachmentChipProps {
  attachment: FileAttachment;
  own: boolean;
  /** Missing while the file is still uploading; then the chip cannot be opened. */
  onOpen?: (attachment: FileAttachment) => Promise<void>;
}

/** The file inside a message: icon, name and size; a tap downloads and opens it. */
export function AttachmentChip({ attachment, own, onOpen }: AttachmentChipProps) {
  const [isOpening, setIsOpening] = useState(false);
  const size = formatFileSize(attachment.size_bytes);
  const iconColor = own ? colors.onPrimary : colors.primary;

  const open = async () => {
    if (!onOpen || isOpening) return;
    setIsOpening(true);
    try {
      await onOpen(attachment);
    } finally {
      setIsOpening(false);
    }
  };

  return (
    <Pressable
      accessibilityRole="button"
      accessibilityLabel={text.chat.attachmentLabel(attachment.file_name, size)}
      accessibilityHint={onOpen ? text.chat.openAttachment : undefined}
      accessibilityState={{ disabled: !onOpen, busy: isOpening }}
      disabled={!onOpen}
      onPress={() => void open()}
      style={({ pressed }) => [styles.chip, own ? styles.chipOwn : styles.chipOther, pressed && styles.pressed]}
    >
      <View style={styles.icon}>
        {isOpening ? (
          <ActivityIndicator size="small" color={iconColor} />
        ) : (
          <Feather name={attachmentIcon(attachment.content_type)} size={20} color={iconColor} />
        )}
      </View>
      <View style={styles.texts}>
        <Text style={[styles.name, own && styles.nameOwn]} numberOfLines={2}>
          {attachment.file_name}
        </Text>
        <Text style={[styles.size, own && styles.sizeOwn]}>
          {isOpening ? text.chat.openingAttachment : size}
        </Text>
      </View>
      {onOpen && !isOpening && <Feather name="download" size={16} color={iconColor} />}
    </Pressable>
  );
}

const styles = StyleSheet.create({
  chip: {
    flexDirection: "row",
    alignItems: "center",
    gap: 10,
    minHeight: 48,
    minWidth: 200,
    marginVertical: 2,
    paddingHorizontal: 10,
    paddingVertical: 8,
  },
  chipOwn: {
    backgroundColor: "rgba(255, 255, 255, 0.14)",
  },
  chipOther: {
    backgroundColor: colors.badge,
  },
  pressed: {
    opacity: 0.8,
  },
  icon: {
    width: 24,
    alignItems: "center",
  },
  texts: {
    flexShrink: 1,
    flexGrow: 1,
  },
  name: {
    color: colors.text,
    fontSize: 14,
    fontWeight: "600",
  },
  nameOwn: {
    color: colors.onPrimary,
  },
  size: {
    marginTop: 2,
    color: colors.muted,
    fontSize: 12,
  },
  sizeOwn: {
    color: colors.onHeaderMuted,
  },
});
