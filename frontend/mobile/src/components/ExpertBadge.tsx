// Small "Verified Expert" pill shown next to an expert's name
import { View } from "react-native";
import { Icon } from "./Icon";
import { Txt } from "./Txt";
import { useLang } from "../i18n/LanguageContext";
import { colors, radius } from "../theme";

export function ExpertBadge() {
  const { t } = useLang();
  return (
    <View
      style={{
        flexDirection: "row",
        alignItems: "center",
        gap: 3,
        backgroundColor: colors.primarySoft,
        paddingVertical: 2,
        paddingHorizontal: 8,
        borderRadius: radius.pill,
      }}
    >
      <Icon name="check" size={12} color={colors.primaryDark} strokeWidth={3} />
      <Txt size={11} weight="semibold" color={colors.primaryDark}>{t.verifiedExpert}</Txt>
    </View>
  );
}
