// Chat with one person. New messages appear by checking the server every few seconds (polling).
import { useCallback, useEffect, useRef, useState } from "react";
import { ActivityIndicator, KeyboardAvoidingView, Pressable, ScrollView, TextInput, View, type ScrollViewInstance } from "react-native";
import { SafeAreaView } from "react-native-safe-area-context";
import { router, useFocusEffect, useLocalSearchParams } from "expo-router";
import { goBack } from "../../components/SubScreen";
import { Avatar } from "../../components/Avatar";
import { ErrorBanner } from "../../components/ErrorBanner";
import { ExpertBadge } from "../../components/ExpertBadge";
import { Icon } from "../../components/Icon";
import { Txt } from "../../components/Txt";
import { useAuth } from "../../auth/AuthContext";
import { forumApi, type Message } from "../../api/forum";
import { keyboardBehavior } from "../../hooks/useKeyboardVisible";
import { useLang } from "../../i18n/LanguageContext";
import { colors, fonts } from "../../theme";

const POLL_MS = 4000;
const MAX = 1000;

// Has anything changed? Avoids re-rendering (and jumping the scroll) when polling finds nothing new
function sameThread(a: Message[], b: Message[]) {
  return a.length === b.length && a[a.length - 1]?.id === b[b.length - 1]?.id;
}

export default function ChatScreen() {
  const { id, name } = useLocalSearchParams<{ id: string; name?: string }>();
  const { authFetch } = useAuth();
  const { t, lang } = useLang();

  const [otherName, setOtherName] = useState(name ?? "");
  const [isExpert, setIsExpert] = useState(false);
  const [messages, setMessages] = useState<Message[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);
  const [text, setText] = useState("");
  const [sending, setSending] = useState(false);
  const sendingRef = useRef(false);
  const scrollRef = useRef<ScrollViewInstance>(null);

  // Name and expert badge for the header
  useEffect(() => {
    if (!id) return;
    forumApi(authFetch)
      .profile(id)
      .then((p) => {
        setOtherName(p.displayName);
        setIsExpert(p.isExpert);
      })
      .catch((e) => setError((e as Error).message));
  }, [authFetch, id]);

  const refresh = useCallback(async () => {
    if (!id || sendingRef.current) return;
    try {
      const list = await forumApi(authFetch).thread(id);
      setMessages((old) => (sameThread(old, list) ? old : list));
      setError(null);
    } catch (e) {
      setError((e as Error).message);
    } finally {
      setLoading(false);
    }
  }, [authFetch, id]);

  // Poll only while this screen is open
  useFocusEffect(
    useCallback(() => {
      refresh();
      const timer = setInterval(refresh, POLL_MS);
      return () => clearInterval(timer);
    }, [refresh]),
  );

  async function send() {
    const content = text.trim();
    if (!id || !content || sendingRef.current) return;

    // Show the message right away, then swap in the saved copy from the server
    const tempId = `pending-${Date.now()}`;
    const pending: Message = { id: tempId, fromMe: true, content, createdAt: new Date().toISOString() };
    sendingRef.current = true;
    setSending(true);
    setText("");
    setMessages((list) => [...list, pending]);
    try {
      const saved = await forumApi(authFetch).send(id, content);
      setMessages((list) => list.map((m) => (m.id === tempId ? saved : m)));
      setError(null);
    } catch (e) {
      setMessages((list) => list.filter((m) => m.id !== tempId));
      setText(content); // give the text back so nothing is lost
      setError((e as Error).message);
    } finally {
      sendingRef.current = false;
      setSending(false);
    }
  }

  const time = (iso: string) =>
    new Date(iso).toLocaleTimeString(lang === "vi" ? "vi-VN" : "en-GB", { hour: "2-digit", minute: "2-digit" });

  const canSend = text.trim().length > 0 && !sending;

  return (
    <SafeAreaView style={{ flex: 1, backgroundColor: colors.bg }}>
      <KeyboardAvoidingView style={{ flex: 1 }} behavior={keyboardBehavior}>
        {/* Header: back button, then the other person (tap to open their profile) */}
        <View style={{ height: 60, flexDirection: "row", alignItems: "center", gap: 6, paddingHorizontal: 8, backgroundColor: "#FFFFFF", borderBottomWidth: 1, borderBottomColor: colors.divider }}>
          <Pressable
            onPress={goBack}
            accessibilityRole="button"
            accessibilityLabel={t.back}
            style={{ width: 44, height: 44, alignItems: "center", justifyContent: "center", transform: [{ scaleX: -1 }] }}
          >
            <Icon name="chevron" size={22} />
          </Pressable>
          {id && (
            <Pressable
              onPress={() => router.push({ pathname: "/user/[id]", params: { id } })}
              accessibilityRole="link"
              accessibilityLabel={`${t.viewProfile}: ${otherName}`}
              style={{ flex: 1, flexDirection: "row", alignItems: "center", gap: 10 }}
            >
              <Avatar id={id} name={otherName || "?"} size={36} />
              <View style={{ flex: 1, gap: 2 }}>
                <Txt size={16} weight="semibold" numberOfLines={1} accessibilityRole="header">{otherName}</Txt>
                {isExpert ? <View style={{ flexDirection: "row" }}><ExpertBadge /></View> : <Txt size={12} color={colors.muted}>{t.viewProfile}</Txt>}
              </View>
            </Pressable>
          )}
        </View>

        <ScrollView
          ref={scrollRef}
          keyboardShouldPersistTaps="handled"
          onContentSizeChange={() => scrollRef.current?.scrollToEnd({ animated: false })}
          contentContainerStyle={{ padding: 16, gap: 8, flexGrow: 1, maxWidth: 720, width: "100%", alignSelf: "center" }}
        >
          {error && <ErrorBanner message={error} onRetry={refresh} />}

          {loading && <ActivityIndicator color={colors.primary} style={{ marginTop: 32 }} />}

          {!loading && messages.length === 0 && (
            <View style={{ flex: 1, alignItems: "center", justifyContent: "center", gap: 10, paddingHorizontal: 24 }}>
              <Icon name="comment" size={32} color={colors.primaryLine} />
              <Txt color={colors.muted} align="center" style={{ lineHeight: 21 }}>
                {t.chatEmpty.replace("{name}", otherName)}
              </Txt>
            </View>
          )}

          {messages.map((m) => {
            const pending = m.id.startsWith("pending-");
            return (
              <View key={m.id} style={{ alignSelf: m.fromMe ? "flex-end" : "flex-start", maxWidth: "80%", gap: 2, opacity: pending ? 0.6 : 1 }}>
                <View
                  style={{
                    backgroundColor: m.fromMe ? colors.primary : "#FFFFFF",
                    borderWidth: m.fromMe ? 0 : 1,
                    borderColor: colors.border,
                    paddingVertical: 9,
                    paddingHorizontal: 13,
                    borderRadius: 18,
                    borderBottomRightRadius: m.fromMe ? 6 : 18,
                    borderBottomLeftRadius: m.fromMe ? 18 : 6,
                  }}
                >
                  <Txt color={m.fromMe ? "#FFFFFF" : colors.text} style={{ lineHeight: 20 }}>{m.content}</Txt>
                </View>
                <Txt size={11} color={colors.muted} align={m.fromMe ? "right" : "left"} style={{ paddingHorizontal: 6 }}>
                  {pending ? t.sending : time(m.createdAt)}
                </Txt>
              </View>
            );
          })}
        </ScrollView>

        {/* Message box */}
        <View style={{ flexDirection: "row", alignItems: "flex-end", gap: 8, padding: 10, backgroundColor: "#FFFFFF", borderTopWidth: 1, borderTopColor: colors.divider }}>
          <TextInput
            value={text}
            onChangeText={setText}
            placeholder={t.messagePlaceholder}
            placeholderTextColor="#8A968B"
            accessibilityLabel={t.messagePlaceholder}
            multiline
            maxLength={MAX}
            style={{
              flex: 1,
              minHeight: 44,
              maxHeight: 120,
              paddingHorizontal: 14,
              paddingVertical: 11,
              borderRadius: 22,
              borderWidth: 1,
              borderColor: colors.border,
              backgroundColor: colors.bg,
              fontFamily: fonts.regular,
              fontSize: 15,
              color: colors.text,
            }}
          />
          <Pressable
            onPress={send}
            disabled={!canSend}
            accessibilityRole="button"
            accessibilityLabel={t.send}
            accessibilityState={{ disabled: !canSend }}
            style={{ width: 44, height: 44, borderRadius: 22, backgroundColor: canSend ? colors.primary : colors.primaryLine, alignItems: "center", justifyContent: "center" }}
          >
            <Icon name="send" size={19} color="#FFFFFF" />
          </Pressable>
        </View>
      </KeyboardAvoidingView>
    </SafeAreaView>
  );
}
