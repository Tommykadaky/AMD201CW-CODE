import { View, type ViewProps } from "react-native";
import { cardShadow, colors, radius } from "../theme";

// White card with 20px corners and a soft shadow - the main building block of the mockup
export function Card({ style, ...rest }: ViewProps) {
  return (
    <View
      {...rest}
      style={[{ backgroundColor: colors.card, borderRadius: radius.card, padding: 16, gap: 12 }, cardShadow, style]}
    />
  );
}
