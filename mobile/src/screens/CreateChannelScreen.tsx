import { useRef } from "react";
import { KeyboardAvoidingView, ScrollView, StyleSheet } from "react-native";
import type { NativeStackScreenProps } from "@react-navigation/native-stack";
import type { AppStackParamList } from "../navigation/RootNavigator";
import { useApi } from "../auth/AuthContext";
import { useAuthForm } from "../auth/useAuthForm";
import { FormError } from "../components/FormError";
import { PrimaryButton } from "../components/PrimaryButton";
import { TextField, type TextInputHandle } from "../components/TextField";
import { text } from "../translations";
import { colors } from "../theme";

type Props = NativeStackScreenProps<AppStackParamList, "CreateChannel">;

// The same limits as the server (BR-5, FR-3.1).
const NAME_MIN_LENGTH = 3;
const NAME_MAX_LENGTH = 40;
const DESCRIPTION_MAX_LENGTH = 500;

function validateName(value: string): string | undefined {
  const length = value.trim().length;
  if (length < NAME_MIN_LENGTH) return text.channels.nameTooShort(NAME_MIN_LENGTH);
  if (length > NAME_MAX_LENGTH) return text.channels.nameTooLong(NAME_MAX_LENGTH);
  return undefined;
}

function validateDescription(value: string): string | undefined {
  return value.trim().length > DESCRIPTION_MAX_LENGTH
    ? text.channels.descriptionTooLong(DESCRIPTION_MAX_LENGTH)
    : undefined;
}

export function CreateChannelScreen({ navigation }: Props) {
  const api = useApi();
  const descriptionRef = useRef<TextInputHandle>(null);
  const { formError, isSubmitting, bind, submit } = useAuthForm({
    initialValues: { name: "", description: "" },
    validate: (values) => ({
      name: validateName(values.name),
      description: validateDescription(values.description),
    }),
    submitValues: async ({ name, description }) => {
      const channel = await api.createChannel({
        name: name.trim(),
        description: description.trim() || undefined,
      });
      // The creator is the owner, so open the new channel instead of going back.
      navigation.replace("ChannelInfo", { channelId: channel.id, name: channel.name });
    },
  });

  return (
    <KeyboardAvoidingView style={styles.flex} behavior="padding">
      <ScrollView contentContainerStyle={styles.content} keyboardShouldPersistTaps="handled">
        <FormError message={formError} />
        <TextField
          {...bind("name")}
          label={text.channels.name}
          hint={text.channels.nameHint(NAME_MIN_LENGTH, NAME_MAX_LENGTH)}
          maxLength={NAME_MAX_LENGTH}
          autoCapitalize="none"
          returnKeyType="next"
          onSubmitEditing={() => descriptionRef.current?.focus()}
        />
        <TextField
          {...bind("description")}
          ref={descriptionRef}
          label={text.channels.description}
          hint={text.channels.descriptionHint(DESCRIPTION_MAX_LENGTH)}
          maxLength={DESCRIPTION_MAX_LENGTH}
          multiline
          style={styles.description}
        />
        <PrimaryButton
          title={text.channels.createButton}
          onPress={() => void submit()}
          loading={isSubmitting}
        />
      </ScrollView>
    </KeyboardAvoidingView>
  );
}

const styles = StyleSheet.create({
  flex: {
    flex: 1,
    backgroundColor: colors.background,
  },
  content: {
    padding: 20,
  },
  description: {
    minHeight: 96,
    paddingTop: 12,
    textAlignVertical: "top",
  },
});
