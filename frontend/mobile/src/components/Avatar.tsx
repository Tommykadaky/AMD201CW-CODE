// Round avatar with the person's first letter. The same user id always gets the same color.
import { View } from "react-native";
import { Txt } from "./Txt";

const AVATAR_COLORS = ["#2E7D32", "#00796B", "#558B2F", "#33691E", "#00695C"];

function avatarColor(id: string) {
  let sum = 0;
  for (const ch of id) sum += ch.charCodeAt(0);
  return AVATAR_COLORS[sum % AVATAR_COLORS.length];
}

function initial(name: string) {
  return name.replace(/^Dr\.?\s*/i, "").charAt(0).toUpperCase() || "?";
}

export function Avatar({ id, name, size = 40 }: { id: string; name: string; size?: number }) {
  return (
    <View
      style={{
        width: size,
        height: size,
        borderRadius: size / 2,
        backgroundColor: avatarColor(id),
        alignItems: "center",
        justifyContent: "center",
      }}
    >
      <Txt size={Math.round(size * 0.38)} weight="semibold" color="#FFFFFF">{initial(name)}</Txt>
    </View>
  );
}
