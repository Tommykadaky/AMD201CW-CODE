// Frame for secondary pages (change password, new post...): top bar with a back button and a title
import type { ReactNode } from "react";
import { Pressable, ScrollView, View } from "react-native";
import { router } from "expo-router";
import { Icon } from "./Icon";
import { Txt } from "./Txt";
import { colors } from "../theme";

interface Props {
  title: string;
  backLabel: string;
  right?: ReactNode;
  children: ReactNode;
}

export function goBack() {
  if (router.canGoBack()) router.back();
  else router.replace("/");
}

export function SubScreen({ title, backLabel, right, children }: Props) {
  return (
    <View style={{ flex: 1, backgroundColor: colors.bg }}>
      <View style={{ flex: 1 }}>
        <View
          style={{
            height: 56,
            flexDirection: "row",
            alignItems: "center",
            gap: 8,
            paddingHorizontal: 8,
            backgroundColor: "#FFFFFF",
            borderBottomWidth: 1,
            borderBottomColor: colors.divider,
          }}
        >
          <Pressable
            onPress={goBack}
            accessibilityRole="button"
            accessibilityLabel={backLabel}
            style={{ width: 44, height: 44, alignItems: "center", justifyContent: "center", transform: [{ scaleX: -1 }] }}
          >
            <Icon name="chevron" size={22} />
          </Pressable>
          <Txt size={17} weight="semibold" style={{ flex: 1 }} accessibilityRole="header">{title}</Txt>
          {right}
        </View>
        <ScrollView
          keyboardShouldPersistTaps="handled"
          contentContainerStyle={{ padding: 20, gap: 16, maxWidth: 560, width: "100%", alignSelf: "center" }}
        >
          {children}
        </ScrollView>
      </View>
    </View>
  );
}
