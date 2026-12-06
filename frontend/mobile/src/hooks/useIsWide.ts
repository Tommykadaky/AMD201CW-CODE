// Wide screen (computer, landscape tablet) -> use the web dashboard layout
import { useWindowDimensions } from "react-native";

export const WIDE_BREAKPOINT = 900;

export function useIsWide() {
  const { width } = useWindowDimensions();
  return width >= WIDE_BREAKPOINT;
}
