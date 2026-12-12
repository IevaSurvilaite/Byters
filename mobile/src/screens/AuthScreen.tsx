import { useEffect, useRef, useState } from "react";
import {
  ActivityIndicator,
  KeyboardAvoidingView,
  Platform,
  Pressable,
  ScrollView,
  StyleSheet,
  Text,
  TextInput,
  View,
} from "react-native";
import { StatusBar } from "expo-status-bar";
import {
  ApiError,
  isValidEmailAddress,
  login,
  logout,
  register,
  resendVerificationEmail,
  type LoginResponse,
  verifyEmail,
} from "../api/auth";

type AuthMode = "login" | "register";
type FormField = "email" | "displayName" | "password";
type FieldErrors = Partial<Record<FormField, string>>;

export function AuthScreen() {
  const [mode, setMode] = useState<AuthMode>("register");
  const [email, setEmail] = useState("");
  const [displayName, setDisplayName] = useState("");
  const [password, setPassword] = useState("");
  const [session, setSession] = useState<LoginResponse | null>(null);
  const [busy, setBusy] = useState(false);
  const [canResend, setCanResend] = useState(false);
  const [message, setMessage] = useState("");
  const [error, setError] = useState("");
  const [fieldErrors, setFieldErrors] = useState<FieldErrors>({});
  const [focusedField, setFocusedField] = useState<FormField | null>(null);
  const [verificationEmail, setVerificationEmail] = useState<string | null>(null);
  const processedVerificationToken = useRef<string | null>(null);

  useEffect(() => {
    if (Platform.OS !== "web" || typeof window === "undefined") {
      return;
    }

    const token = new URL(window.location.href).searchParams.get("token");
    if (!token || processedVerificationToken.current === token) {
      return;
    }
    processedVerificationToken.current = token;

    setBusy(true);
    clearFeedback();
    void verifyEmail(token)
      .then((result) => {
        const verifiedUrl = new URL(window.location.href);
        verifiedUrl.searchParams.delete("token");
        window.history.replaceState(
          {},
          "",
          `${verifiedUrl.pathname}${verifiedUrl.search}${verifiedUrl.hash}`,
        );
        setSession(result);
        setCanResend(false);
      })
      .catch((requestError: unknown) => {
        setError(
          requestError instanceof Error
            ? requestError.message
            : "Nepavyko patvirtinti el. pašto adreso.",
        );
      })
      .finally(() => setBusy(false));
  }, []);

  const clearFeedback = () => {
    setMessage("");
    setError("");
    setFieldErrors({});
  };

  const clearFieldError = (field: FormField) => {
    setFieldErrors((current) => {
      const next = { ...current };
      delete next[field];
      return next;
    });
    setError("");
  };

  const submit = async () => {
    clearFeedback();

    const validationErrors: FieldErrors = {};
    if (!isValidEmailAddress(email)) {
      validationErrors.email =
        "Įveskite galiojantį el. pašto adresą.";
    }
    if (
      mode === "register" &&
      (displayName.trim().length < 2 || displayName.length > 50)
    ) {
      validationErrors.displayName =
        "Rodomas vardas turi būti nuo 2 iki 50 simbolių.";
    }
    if (password.length < 8) {
      validationErrors.password = "Slaptažodis turi būti bent 8 simbolių.";
    }
    if (Object.keys(validationErrors).length > 0) {
      setFieldErrors(validationErrors);
      return;
    }

    setBusy(true);
    try {
      if (mode === "register") {
        await register(email, displayName, password);
        setVerificationEmail(email);
        setCanResend(false);
        return;
      }

      const result = await login(email, password);
      setSession(result);
      setCanResend(false);
    } catch (requestError) {
      const requestFieldErrors = mapApiErrorToFields(requestError, mode);
      if (Object.keys(requestFieldErrors).length > 0) {
        setFieldErrors(requestFieldErrors);
      } else {
        setError(
          requestError instanceof Error
            ? requestError.message
            : "Nepavyko susisiekti su serveriu.",
        );
      }
      if (
        requestError instanceof ApiError &&
        (requestError.errorCode === "EMAIL_NOT_VERIFIED" ||
          requestError.errorCode === "EMAIL_DELIVERY_FAILED")
      ) {
        setCanResend(true);
      }
    } finally {
      setBusy(false);
    }
  };

  const resendEmail = async () => {
    clearFeedback();
    if (!isValidEmailAddress(email)) {
      setFieldErrors({
        email: "Įveskite galiojantį el. pašto adresą.",
      });
      return;
    }

    setBusy(true);
    try {
      const result = await resendVerificationEmail(email);
      setMessage(result.message);
    } catch (requestError) {
      const requestFieldErrors = mapApiErrorToFields(requestError, "resend");
      if (Object.keys(requestFieldErrors).length > 0) {
        setFieldErrors(requestFieldErrors);
      } else {
        setError(
          requestError instanceof Error
            ? requestError.message
            : "Nepavyko susisiekti su serveriu.",
        );
      }
    } finally {
      setBusy(false);
    }
  };

  const signOut = async () => {
    if (!session) {
      return;
    }

    clearFeedback();
    setBusy(true);
    try {
      await logout(session.accessToken);
      setSession(null);
      setPassword("");
      setMessage("Atsijungėte.");
    } catch (requestError) {
      setError(
        requestError instanceof Error
          ? requestError.message
          : "Nepavyko atsijungti.",
      );
    } finally {
      setBusy(false);
    }
  };

  return (
    <KeyboardAvoidingView
      style={styles.screen}
      behavior={Platform.OS === "ios" ? "padding" : undefined}
    >
      <StatusBar style="dark" />
      <ScrollView
        contentContainerStyle={styles.content}
        keyboardShouldPersistTaps="handled"
      >
        <Text style={styles.brand}>LinkSpace</Text>

        {verificationEmail ? (
          <View style={styles.card}>
            <Text style={[styles.title, styles.verificationText]}>
              Patikrinkite savo el. paštą.
            </Text>
            <Text style={[styles.message, styles.verificationText]}>
              Išsiuntėme patvirtinimo nuorodą adresu {verificationEmail}.
              Nuoroda galioja 24 valandas.
            </Text>
            <Pressable
              accessibilityRole="button"
              onPress={() => {
                setVerificationEmail(null);
                setEmail("");
                setMode("register");
                clearFeedback();
              }}
              style={styles.secondaryButton}
            >
              <Text style={styles.secondaryButtonText}>Pakeisti el. paštą</Text>
            </Pressable>
          </View>
        ) : session ? (
          <View style={styles.card}>
            <Text style={styles.email}>{session.user.displayName}</Text>
            <Text style={styles.email}>{session.user.email}</Text>
            <Text style={styles.hint}>
              El. paštas patvirtintas. Dabar esate prisijungę.
            </Text>
            <Pressable
              accessibilityRole="button"
              disabled={busy}
              onPress={() => void signOut()}
              style={[styles.primaryButton, busy && styles.disabledButton]}
            >
              {busy ? (
                <ActivityIndicator color="#FFFFFF" />
              ) : (
                <Text style={styles.primaryButtonText}>Atsijungti</Text>
              )}
            </Pressable>
          </View>
        ) : (
          <View style={styles.card}>
            <View style={styles.tabs}>
              <ModeButton
                label="Registruotis"
                selected={mode === "register"}
                onPress={() => {
                  setMode("register");
                  setFocusedField(null);
                  clearFeedback();
                }}
              />
              <ModeButton
                label="Prisijungti"
                selected={mode === "login"}
                onPress={() => {
                  setMode("login");
                  setFocusedField(null);
                  clearFeedback();
                }}
              />
            </View>

            <Text style={styles.title}>
              {mode === "register" ? "Sukurti paskyrą" : "Prisijungti"}
            </Text>

            {mode === "register" && (
              <TextInput
                accessibilityLabel="Rodomas vardas"
                accessibilityHint={fieldErrors.displayName}
                autoCapitalize="words"
                maxLength={50}
                onFocus={() => setFocusedField("displayName")}
                onChangeText={(value) => {
                  setDisplayName(value);
                  clearFieldError("displayName");
                }}
                placeholder="Rodomas vardas"
                style={[
                  styles.input,
                  fieldErrors.displayName && styles.inputError,
                ]}
                value={displayName}
              />
            )}
            {mode === "register" && focusedField === "displayName" ? (
              <Text style={styles.fieldHint}>
                Rodomas vardas turi būti nuo 2 iki 50 simbolių.
              </Text>
            ) : null}
            {fieldErrors.displayName ? (
              <Text style={styles.fieldError}>{fieldErrors.displayName}</Text>
            ) : null}

            <TextInput
              accessibilityLabel="El. paštas"
              accessibilityHint={fieldErrors.email}
              autoCapitalize="none"
              autoComplete="email"
              keyboardType="email-address"
              maxLength={254}
              onFocus={() => setFocusedField("email")}
              onChangeText={(value) => {
                setEmail(value);
                clearFieldError("email");
              }}
              placeholder="El. paštas"
              style={[styles.input, fieldErrors.email && styles.inputError]}
              textContentType="emailAddress"
              value={email}
            />
            {mode === "register" && focusedField === "email" ? (
              <Text style={styles.fieldHint}>
                Įveskite galiojantį el. pašto adresą (iki 254 simbolių), pvz.,
                vardas@pavyzdys.lt.
              </Text>
            ) : null}
            {fieldErrors.email ? (
              <Text style={styles.fieldError}>{fieldErrors.email}</Text>
            ) : null}
            <TextInput
              accessibilityLabel="Slaptažodis"
              accessibilityHint={fieldErrors.password}
              autoCapitalize="none"
              autoComplete={
                mode === "register" ? "new-password" : "current-password"
              }
              onFocus={() => setFocusedField("password")}
              onChangeText={(value) => {
                setPassword(value);
                clearFieldError("password");
              }}
              onSubmitEditing={() => void submit()}
              placeholder="Slaptažodis (bent 8 simboliai)"
              returnKeyType="done"
              secureTextEntry
              style={[
                styles.input,
                fieldErrors.password && styles.inputError,
              ]}
              textContentType={
                mode === "register" ? "newPassword" : "password"
              }
              value={password}
            />
            {mode === "register" && focusedField === "password" ? (
              <Text style={styles.fieldHint}>
                Slaptažodis turi būti bent 8 simbolių.
              </Text>
            ) : null}
            {fieldErrors.password ? (
              <Text style={styles.fieldError}>{fieldErrors.password}</Text>
            ) : null}

            <Pressable
              accessibilityRole="button"
              disabled={busy}
              onPress={() => void submit()}
              style={[styles.primaryButton, busy && styles.disabledButton]}
            >
              {busy ? (
                <ActivityIndicator color="#FFFFFF" />
              ) : (
                <Text style={styles.primaryButtonText}>
                  {mode === "register" ? "Registruotis" : "Prisijungti"}
                </Text>
              )}
            </Pressable>

            {canResend && (
              <Pressable
                accessibilityRole="button"
                disabled={busy}
                onPress={() => void resendEmail()}
                style={styles.secondaryButton}
              >
                <Text style={styles.secondaryButtonText}>
                  Išsiųsti patvirtinimo laišką dar kartą
                </Text>
              </Pressable>
            )}

            {message ? <Text style={styles.message}>{message}</Text> : null}
            {error ? <Text style={styles.error}>{error}</Text> : null}
          </View>
        )}
      </ScrollView>
    </KeyboardAvoidingView>
  );
}

interface ModeButtonProps {
  label: string;
  selected: boolean;
  onPress: () => void;
}

function mapApiErrorToFields(
  error: unknown,
  mode: AuthMode | "resend",
): FieldErrors {
  if (!(error instanceof ApiError)) {
    return {};
  }

  const fieldErrors: FieldErrors = {};
  for (const [key, message] of Object.entries(error.details ?? {})) {
    const normalizedKey = key.toLowerCase().replace(/[^a-z]/g, "");
    if (!message) {
      continue;
    }
    if (normalizedKey.includes("email")) {
      fieldErrors.email = message;
    } else if (normalizedKey.includes("displayname")) {
      fieldErrors.displayName = message;
    } else if (normalizedKey.includes("password")) {
      fieldErrors.password = message;
    }
  }

  if (Object.keys(fieldErrors).length > 0) {
    return fieldErrors;
  }
  if (mode === "register" && error.errorCode === "EMAIL_TAKEN") {
    return { email: error.message };
  }
  if (mode === "login" && error.errorCode === "INVALID_CREDENTIALS") {
    return { email: error.message, password: error.message };
  }
  if (mode === "login" && error.errorCode === "EMAIL_NOT_VERIFIED") {
    return { email: error.message };
  }
  return {};
}

function ModeButton({ label, selected, onPress }: ModeButtonProps) {
  return (
    <Pressable
      accessibilityRole="button"
      onPress={onPress}
      style={[styles.tab, selected && styles.selectedTab]}
    >
      <Text style={[styles.tabText, selected && styles.selectedTabText]}>
        {label}
      </Text>
    </Pressable>
  );
}

const styles = StyleSheet.create({
  screen: {
    flex: 1,
    backgroundColor: "#F5F7FC",
  },
  content: {
    flexGrow: 1,
    justifyContent: "center",
    alignItems: "center",
    padding: 24,
  },
  brand: {
    color: "#192A56",
    fontSize: 36,
    fontWeight: "700",
    transform: [{ translateY: -8 }],
  },
  card: {
    width: "100%",
    maxWidth: 420,
    padding: 24,
    borderRadius: 16,
    backgroundColor: "#FFFFFF",
    elevation: 2,
    shadowColor: "#192A56",
    shadowOffset: { width: 0, height: 4 },
    shadowOpacity: 0.08,
    shadowRadius: 14,
  },
  tabs: {
    flexDirection: "row",
    gap: 8,
    marginBottom: 24,
    padding: 4,
    borderRadius: 10,
    backgroundColor: "#F0F2F8",
  },
  tab: {
    flex: 1,
    alignItems: "center",
    paddingVertical: 10,
    borderRadius: 8,
  },
  selectedTab: {
    backgroundColor: "#FFFFFF",
  },
  tabText: {
    color: "#5B6478",
    fontSize: 14,
    fontWeight: "600",
  },
  selectedTabText: {
    color: "#3157D5",
  },
  title: {
    marginBottom: 18,
    color: "#192A56",
    fontSize: 22,
    fontWeight: "700",
  },
  input: {
    minHeight: 48,
    marginBottom: 12,
    paddingHorizontal: 14,
    borderWidth: 1,
    borderColor: "#D9DEEA",
    borderRadius: 9,
    color: "#25304A",
    fontSize: 16,
    backgroundColor: "#FFFFFF",
  },
  inputError: {
    marginBottom: 4,
    borderColor: "#D92D20",
  },
  fieldError: {
    marginBottom: 10,
    color: "#B42318",
    fontSize: 13,
    lineHeight: 18,
  },
  fieldHint: {
    marginTop: -6,
    marginBottom: 10,
    color: "#667085",
    fontSize: 13,
    lineHeight: 18,
  },
  primaryButton: {
    minHeight: 48,
    alignItems: "center",
    justifyContent: "center",
    marginTop: 6,
    paddingHorizontal: 16,
    borderRadius: 9,
    backgroundColor: "#3157D5",
  },
  disabledButton: {
    opacity: 0.65,
  },
  primaryButtonText: {
    color: "#FFFFFF",
    fontSize: 16,
    fontWeight: "700",
  },
  secondaryButton: {
    alignItems: "center",
    paddingVertical: 14,
  },
  secondaryButtonText: {
    color: "#3157D5",
    fontSize: 14,
    fontWeight: "600",
    textAlign: "center",
  },
  message: {
    marginTop: 14,
    color: "#146C43",
    fontSize: 14,
    lineHeight: 20,
  },
  verificationText: {
    textAlign: "center",
  },
  error: {
    marginTop: 14,
    color: "#B42318",
    fontSize: 14,
    lineHeight: 20,
  },
  hint: {
    marginTop: 16,
    color: "#667085",
    fontSize: 13,
    lineHeight: 19,
  },
  email: {
    marginBottom: 8,
    color: "#5B6478",
    fontSize: 15,
  },
});
