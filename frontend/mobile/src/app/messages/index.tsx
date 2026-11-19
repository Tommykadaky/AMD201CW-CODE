// Inbox: everyone you have messaged or who messaged you, newest conversation first.
import { useCallback, useState } from "react";
import { ActivityIndicator, Pressable, View } from "react-native";
import { router, useFocusEffect } from "expo-router";
import { SubScreen } from "../../components/SubScreen";
import { Avatar } from "../../components/Avatar";
import { Card } from "../../components/Card";
import { ErrorBanner } from "../../components/ErrorBanner";
import { ExpertBadge } from "../../components/ExpertBadge";
import { Txt } from "../../components/Txt";
import { useAuth } from "../../auth/AuthContext";
import { forumApi, type Conversation } from "../../api/forum";
import { timeAgo, useLang } from "../../i18n/LanguageContext";
import { colors } from "../../theme";

export default function InboxScreen() {
  const { authFetch } = useAuth();
  const { t, lang } = useLang();

  const [items, setItems] = useState<Conversation[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);

  const load = useCallback(async () => {
    setError(null);
    try {
      setItems(await forumApi(authFetch).conversations());
    } catch (e) {
      setError((e as Error).message);
    } finally {
      setLoading(false);
    }
  }, [authFetch]);

  // Reload when coming back from a chat, so unread counts and last messages are fresh
  useFocusEffect(
    useCallback(() => {
      load();
    }, [load]),
  );

  return (
    <SubScreen title={t.messages} backLabel={t.back}>
      {error && <ErrorBanner message={error} onRetry={load} />}

      {loading && items.length === 0 && <ActivityIndicator color={colors.primary} style={{ marginTop: 32 }} />}

      {!loading && !error && items.length === 0 && (
        <Txt color={colors.muted} align="center" style={{ marginTop: 32, paddingHorizontal: 12, lineHeight: 21 }}>{t.noMessages}</Txt>
      )}

      {items.map((c) => {
        const unread = c.unreadCount > 0;
        return (
          <Pressable
            key={c.otherUserId}
            onPress={() => router.push({ pathname: "/messages/[id]", params: { id: c.otherUserId, name: c.otherName } })}
            accessibilityRole="button"
            accessibilityLabel={`${c.otherName}. ${unread ? `${c.unreadCount} ${t.unread}. ` : ""}${c.lastMessage}`}
          >
            <Card style={{ flexDirection: "row", alignItems: "center", gap: 12, paddingVertical: 14 }}>
              <Avatar id={c.otherUserId} name={c.otherName} size={46} />
              <View style={{ flex: 1, gap: 3 }}>
                <View style={{ flexDirection: "row", alignItems: "center", gap: 6 }}>
                  <Txt weight={unread ? "bold" : "semibold"} numberOfLines={1} style={{ flexShrink: 1 }}>{c.otherName}</Txt>
                  {c.otherIsExpert && <ExpertBadge />}
                  <View style={{ flex: 1 }} />
                  <Txt size={12} color={unread ? colors.primary : colors.muted}>{timeAgo(c.lastAt, t, lang)}</Txt>
                </View>
                <View style={{ flexDirection: "row", alignItems: "center", gap: 8 }}>
                  <Txt size={13} numberOfLines={1} color={unread ? colors.text : colors.muted} weight={unread ? "semibold" : "regular"} style={{ flex: 1 }}>
                    {c.lastFromMe ? `${t.you}: ` : ""}{c.lastMessage}
                  </Txt>
                  {unread && (
                    <View style={{ minWidth: 20, height: 20, paddingHorizontal: 6, borderRadius: 10, backgroundColor: colors.primary, alignItems: "center", justifyContent: "center" }}>
                      <Txt size={11} weight="bold" color="#FFFFFF">{c.unreadCount}</Txt>
                    </View>
                  )}
                </View>
              </View>
            </Card>
          </Pressable>
        );
      })}
    </SubScreen>
  );
}
