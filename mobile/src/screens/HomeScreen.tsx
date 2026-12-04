import { useCallback, useEffect, useState } from "react";
import {
  ActivityIndicator,
  Pressable,
  StyleSheet,
  Text,
  View,
} from "react-native";
import { StatusBar } from "expo-status-bar";
import { checkApiHealth } from "../api/client";

type ApiStatus = "checking" | "online" | "offline";

export function HomeScreen() {
  const [status, setStatus] = useState<ApiStatus>("checking");
  const [errorMessage, setErrorMessage] = useState("");

  const refreshHealth = useCallback(async () => {
    setStatus("checking");
    setErrorMessage("");

    try {
      await checkApiHealth();
      setStatus("online");
    } catch (error) {
      setStatus("offline");
      setErrorMessage(
        error instanceof Error ? error.message : "Nežinoma ryšio klaida.",
      );
    }
  }, []);

  useEffect(() => {
    void refreshHealth();
  }, [refreshHealth]);

  return (
    <View style={styles.container}>
      <StatusBar style="dark" />
      <Text style={styles.brand}>LinkSpace</Text>
      <Text style={styles.subtitle}>Komandos pokalbiai vienoje vietoje</Text>

      <View style={styles.statusCard}>
        {status === "checking" ? (
          <ActivityIndicator color="#3157D5" />
        ) : (
          <View
            style={[
              styles.statusDot,
              status === "online" ? styles.online : styles.offline,
            ]}
          />
        )}
        <Text style={styles.statusText}>
          {status === "checking"
            ? "Tikrinamas serveris..."
            : status === "online"
              ? "Serveris pasiekiamas"
              : "Serveris nepasiekiamas"}
        </Text>
      </View>

      {status === "offline" && (
        <>
          <Text style={styles.error}>{errorMessage}</Text>
          <Pressable
            accessibilityRole="button"
            onPress={() => void refreshHealth()}
            style={styles.button}
          >
            <Text style={styles.buttonText}>Bandyti dar kartą</Text>
          </Pressable>
        </>
      )}
    </View>
  );
}

const styles = StyleSheet.create({
  container: {
    flex: 1,
    alignItems: "center",
    justifyContent: "center",
    padding: 24,
    backgroundColor: "#F5F7FC",
  },
  brand: {
    color: "#192A56",
    fontSize: 36,
    fontWeight: "700",
  },
  subtitle: {
    marginTop: 8,
    color: "#5B6478",
    fontSize: 16,
    textAlign: "center",
  },
  statusCard: {
    flexDirection: "row",
    alignItems: "center",
    gap: 10,
    marginTop: 36,
    paddingHorizontal: 18,
    paddingVertical: 14,
    borderRadius: 12,
    backgroundColor: "#FFFFFF",
  },
  statusDot: {
    width: 10,
    height: 10,
    borderRadius: 5,
  },
  online: {
    backgroundColor: "#198754",
  },
  offline: {
    backgroundColor: "#C62828",
  },
  statusText: {
    color: "#25304A",
    fontSize: 15,
  },
  error: {
    marginTop: 16,
    color: "#9B1C1C",
    textAlign: "center",
  },
  button: {
    marginTop: 18,
    paddingHorizontal: 20,
    paddingVertical: 12,
    borderRadius: 8,
    backgroundColor: "#3157D5",
  },
  buttonText: {
    color: "#FFFFFF",
    fontWeight: "600",
  },
});
