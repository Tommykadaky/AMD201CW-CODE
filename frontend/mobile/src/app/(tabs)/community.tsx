// Community screen: browse posts (all / experts / following), like, follow, post and delete.
// Tap an author to open their profile; the chat icon opens your private messages.
// Real data from the Forum service (services/forum).
import { useCallback, useState } from "react";
import { ActivityIndicator, Pressable, RefreshControl, ScrollView, View } from "react-native";
import { router, useFocusEffect } from "expo-router";
import { Screen } from "../../components/Screen";
import { ErrorBanner } from "../../components/ErrorBanner";
import { Icon } from "../../components/Icon";
import { PostCard } from "../../components/PostCard";
import { Txt } from "../../components/Txt";
import { useAuth } from "../../auth/AuthContext";
import { forumApi, type Post, type PostFilter } from "../../api/forum";
import { usePostActions } from "../../hooks/usePostActions";
import { useLang } from "../../i18n/LanguageContext";
import { colors, radius } from "../../theme";

export default function CommunityScreen() {
  const { authFetch } = useAuth();
  const { t } = useLang();

  const [filter, setFilter] = useState<PostFilter>("all");
  const [posts, setPosts] = useState<Post[]>([]);
  const [loading, setLoading] = useState(true);
  const [refreshing, setRefreshing] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [unread, setUnread] = useState(0);

  const load = useCallback(
    async (which: PostFilter, mode: "initial" | "refresh" = "initial") => {
      if (mode === "refresh") setRefreshing(true);
      else setLoading(true);
      setError(null);
      try {
        setPosts(await forumApi(authFetch).list(which));
      } catch (e) {
        setError((e as Error).message);
      } finally {
        setLoading(false);
        setRefreshing(false);
      }
    },
    [authFetch],
  );

  // Reload every time this tab comes back into view (e.g. after posting or reading messages)
  useFocusEffect(
    useCallback(() => {
      load(filter);
      forumApi(authFetch)
        .unreadCount()
        .then((r) => setUnread(r.count))
        .catch(() => {}); // the badge is optional, never block the feed
    }, [load, filter, authFetch]),
  );

  const { toggleLike, toggleFollow, remove } = usePostActions({
    setPosts,
    setError,
    // On the Following tab, unfollowing someone hides their posts
    onFollowChanged: (authorId, following) => {
      if (!following && filter === "following") setPosts((list) => list.filter((x) => x.authorId !== authorId));
    },
  });

  const filters: { key: PostFilter; label: string }[] = [
    { key: "all", label: t.allPosts },
    { key: "experts", label: t.expertGuides },
    { key: "following", label: t.following },
  ];
  const emptyText = { all: t.emptyAll, experts: t.emptyExperts, following: t.emptyFollowing }[filter];

  return (
    <Screen>
      {/* Header + filters */}
      <View style={{ paddingHorizontal: 20, paddingTop: 20, paddingBottom: 12, gap: 14, backgroundColor: "#FFFFFF", borderBottomWidth: 1, borderBottomColor: colors.divider }}>
        <View style={{ flexDirection: "row", alignItems: "center", gap: 12 }}>
          <Txt size={24} weight="bold" accessibilityRole="header" style={{ flex: 1 }}>{t.community}</Txt>

          {/* Private messages, with a badge for unread ones */}
          <Pressable
            onPress={() => router.push("/messages")}
            accessibilityRole="button"
            accessibilityLabel={unread > 0 ? `${t.messages}, ${unread} ${t.unread}` : t.messages}
            style={{ width: 40, height: 40, borderRadius: 12, borderWidth: 1, borderColor: colors.border, alignItems: "center", justifyContent: "center" }}
          >
            <Icon name="comment" size={20} color={colors.text} />
            {unread > 0 && (
              <View style={{ position: "absolute", top: -5, right: -5, minWidth: 20, height: 20, paddingHorizontal: 5, borderRadius: 10, backgroundColor: colors.danger, alignItems: "center", justifyContent: "center", borderWidth: 2, borderColor: "#FFFFFF" }}>
                <Txt size={10} weight="bold" color="#FFFFFF">{unread > 99 ? "99+" : unread}</Txt>
              </View>
            )}
          </Pressable>

          <Pressable
            onPress={() => router.push("/new-post")}
            accessibilityRole="button"
            style={{ height: 40, paddingHorizontal: 14, borderRadius: 12, backgroundColor: colors.primary, flexDirection: "row", alignItems: "center", gap: 6 }}
          >
            <Icon name="plus" size={16} color="#FFFFFF" strokeWidth={2.4} />
            <Txt weight="semibold" color="#FFFFFF">{t.createPost}</Txt>
          </Pressable>
        </View>
        <ScrollView horizontal showsHorizontalScrollIndicator={false} contentContainerStyle={{ gap: 8 }} accessibilityRole="tablist">
          {filters.map(({ key, label }) => {
            const on = filter === key;
            return (
              <Pressable
                key={key}
                accessibilityRole="tab"
                accessibilityState={{ selected: on }}
                onPress={() => setFilter(key)}
                style={{ height: 36, paddingHorizontal: 14, borderRadius: radius.pill, borderWidth: 1, borderColor: on ? colors.primary : colors.border, backgroundColor: on ? colors.primary : "#FFFFFF", justifyContent: "center" }}
              >
                <Txt size={13} weight="semibold" color={on ? "#FFFFFF" : colors.text}>{label}</Txt>
              </Pressable>
            );
          })}
        </ScrollView>
      </View>

      <ScrollView
        contentContainerStyle={{ padding: 20, gap: 14, flexGrow: 1 }}
        refreshControl={<RefreshControl refreshing={refreshing} onRefresh={() => load(filter, "refresh")} tintColor={colors.primary} colors={[colors.primary]} />}
      >
        {error && <ErrorBanner message={error} onRetry={() => load(filter)} />}

        {loading && posts.length === 0 && <ActivityIndicator color={colors.primary} style={{ marginTop: 32 }} />}

        {!loading && !error && posts.length === 0 && (
          <Txt color={colors.muted} align="center" style={{ marginTop: 32, paddingHorizontal: 12, lineHeight: 21 }}>{emptyText}</Txt>
        )}

        {posts.map((p) => (
          <PostCard key={p.id} post={p} onLike={toggleLike} onFollow={toggleFollow} onDelete={remove} />
        ))}
      </ScrollView>
    </Screen>
  );
}
