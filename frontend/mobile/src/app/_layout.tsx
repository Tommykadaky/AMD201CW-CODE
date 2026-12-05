// Root layout: loads the Inter font, wraps AuthProvider + LanguageProvider
import { Stack } from "expo-router";
import { ActivityIndicator, View } from "react-native";
import {
  useFonts,
  Inter_400Regular,
  Inter_500Medium,
  Inter_600SemiBold,
  Inter_700Bold,
} from "@expo-google-fonts/inter";
import { AuthProvider, useAuth } from "../auth/AuthContext";
import { LanguageProvider } from "../i18n/LanguageContext";
import { colors } from "../theme";

function RootStack() {
  const { ready, user } = useAuth();

  if (!ready) {
    return (
      <View style={{ flex: 1, alignItems: "center", justifyContent: "center", backgroundColor: colors.bg }}>
        <ActivityIndicator color={colors.primary} />
      </View>
    );
  }

  // Logged out -> only login/register; logged in -> the tabs.
  // redirectTo says where to go when the state changes. Without it Expo Router goes to the "anchor"
  // page (Garden "/"), which is also locked after logging out, so the user would get stuck.
  return (
    <Stack screenOptions={{ headerShown: false, contentStyle: { backgroundColor: colors.bg } }}>
      <Stack.Protected guard={!user} redirectTo="/">
        <Stack.Screen name="login" />
        <Stack.Screen name="register" />
        <Stack.Screen name="forgot-password" />
      </Stack.Protected>
      <Stack.Protected guard={!!user} redirectTo="/login">
        <Stack.Screen name="(tabs)" />
        <Stack.Screen name="change-password" />
        <Stack.Screen name="notifications" />
        <Stack.Screen name="pair-device" />
        <Stack.Screen name="new-post" options={{ presentation: "modal" }} />
        <Stack.Screen name="user/[id]" />
        <Stack.Screen name="messages/index" />
        <Stack.Screen name="messages/[id]" />
      </Stack.Protected>
    </Stack>
  );
}

export default function RootLayout() {
  const [fontsLoaded] = useFonts({ Inter_400Regular, Inter_500Medium, Inter_600SemiBold, Inter_700Bold });

  if (!fontsLoaded) return null;

  return (
    <LanguageProvider>
      <AuthProvider>
        <RootStack />
      </AuthProvider>
    </LanguageProvider>
  );
}
