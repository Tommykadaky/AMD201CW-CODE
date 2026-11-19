// Red error strip with an optional "Try again" button
import { Pressable, View } from "react-native";
import { Icon } from "./Icon";
import { Txt } from "./Txt";
import { useLang } from "../i18n/LanguageContext";
import { colors } from "../theme";

export function ErrorBanner({ message, onRetry }: { message: string; onRetry?: () => void }) {
  const { t } = useLang();
  return (
    <View
      accessibilityRole="alert"
      style={{ flexDirection: "row", gap: 10, alignItems: "center", backgroundColor: "#FDECEC", borderRadius: 12, padding: 12 }}
    >
      <Icon name="alert" size={18} color={colors.danger} />
      <Txt size={13} weight="medium" color={colors.danger} style={{ flex: 1 }}>{message}</Txt>
      {onRetry && (
        <Pressable onPress={onRetry} accessibilityRole="button" hitSlop={8}>
          <Txt size={13} weight="semibold" color={colors.danger}>{t.retry}</Txt>
        </Pressable>
      )}
    </View>
  );
}
