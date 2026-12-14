import { useCallback, useState, type ReactElement } from "react";
import { Modal, Pressable, StyleSheet, Text, View } from "react-native";
import { text } from "../translations";
import { colors } from "../theme";

export interface DialogAction {
  label: string;
  destructive?: boolean;
  onPress: () => void;
}

export interface DialogOptions {
  title: string;
  message?: string;
  actions: DialogAction[];
}

/**
 * Menu or confirmation shown above the screen. Unlike Alert.alert it works the same
 * on the phone and in the browser build.
 */
export function useActionDialog(): { dialog: ReactElement; show: (options: DialogOptions) => void } {
  const [options, setOptions] = useState<DialogOptions>();
  const close = useCallback(() => setOptions(undefined), []);
  const show = useCallback((next: DialogOptions) => setOptions(next), []);

  const dialog = (
    <Modal
      visible={options !== undefined}
      transparent
      animationType="fade"
      // Android: the dark backdrop also covers the status bar, like in the browser.
      statusBarTranslucent
      onRequestClose={close}
    >
      <Pressable style={styles.backdrop} onPress={close} accessibilityLabel={text.common.cancel}>
        {/* Taps inside the box must not close the dialog. */}
        <Pressable style={styles.box} onPress={() => undefined}>
          {options && (
            <>
              <Text style={styles.title}>{options.title}</Text>
              {options.message && <Text style={styles.message}>{options.message}</Text>}
              <View style={styles.actions}>
                {options.actions.map((action) => (
                  <Pressable
                    key={action.label}
                    accessibilityRole="button"
                    onPress={() => {
                      close();
                      action.onPress();
                    }}
                    style={({ pressed }) => [styles.action, pressed && styles.pressed]}
                  >
                    <Text style={[styles.actionText, action.destructive && styles.destructive]}>
                      {action.label}
                    </Text>
                  </Pressable>
                ))}
                <Pressable
                  accessibilityRole="button"
                  onPress={close}
                  style={({ pressed }) => [styles.action, pressed && styles.pressed]}
                >
                  <Text style={[styles.actionText, styles.cancel]}>{text.common.cancel}</Text>
                </Pressable>
              </View>
            </>
          )}
        </Pressable>
      </Pressable>
    </Modal>
  );

  return { dialog, show };
}

const styles = StyleSheet.create({
  backdrop: {
    flex: 1,
    alignItems: "center",
    justifyContent: "center",
    padding: 24,
    backgroundColor: "rgba(31, 29, 61, 0.45)",
  },
  box: {
    width: "100%",
    maxWidth: 360,
    paddingTop: 20,
    backgroundColor: colors.surface,
  },
  title: {
    paddingHorizontal: 20,
    color: colors.title,
    fontSize: 17,
    fontWeight: "600",
  },
  message: {
    marginTop: 6,
    paddingHorizontal: 20,
    color: colors.muted,
    fontSize: 15,
  },
  actions: {
    marginTop: 12,
    borderTopWidth: StyleSheet.hairlineWidth,
    borderTopColor: colors.border,
  },
  action: {
    minHeight: 48,
    justifyContent: "center",
    paddingHorizontal: 20,
  },
  pressed: {
    backgroundColor: colors.segment,
  },
  actionText: {
    color: colors.primary,
    fontSize: 16,
    fontWeight: "600",
  },
  destructive: {
    color: colors.error,
  },
  cancel: {
    color: colors.muted,
  },
});
