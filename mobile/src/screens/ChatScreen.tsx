import type { NativeStackScreenProps } from "@react-navigation/native-stack";
import type { AppStackParamList } from "../navigation/RootNavigator";
import { StateMessage } from "../components/StateMessage";

type Props = NativeStackScreenProps<AppStackParamList, "Chat">;

export function ChatScreen({ route }: Props) {
  return (
    <StateMessage
      title={route.params.title}
      description="Pokalbio ekranas bus kitame žingsnyje."
    />
  );
}
