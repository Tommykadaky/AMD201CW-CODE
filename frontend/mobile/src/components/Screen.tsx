// Page frame: light green background.
// On wide screens the content gets a max width and is centred so it is easy to read.
import type { ReactNode } from "react";
import { View } from "react-native";
import { useIsWide } from "../hooks/useIsWide";
import { colors } from "../theme";

export function Screen({ children, maxWidth = 720 }: { children: ReactNode; maxWidth?: number | null }) {
  const wide = useIsWide();
  return (
    <View style={{ flex: 1, backgroundColor: colors.bg }}>
      <View
        style={[
          { flex: 1 },
          wide && maxWidth ? { width: "100%", maxWidth, alignSelf: "center", paddingTop: 12 } : null,
        ]}
      >
        {children}
      </View>
    </View>
  );
}
