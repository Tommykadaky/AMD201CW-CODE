// A user's profile: name, expert badge, followers / following / posts / likes received,
// Follow and Message buttons, and everything they have posted.
// Follower count and likes help you judge how trusted someone is before taking their advice.
import { useCallback, useState } from "react";
import { ActivityIndicator, Pressable, View } from "react-native";
import { router, useFocusEffect, useLocalSearchParams } from "expo-router";
import { SubScreen } from "../../components/SubScreen";
import { Avatar } from "../../components/Avatar";
import { Card } from "../../components/Card";
import { ErrorBanner } from "../../components/ErrorBanner";
import { ExpertBadge } from "../../components/ExpertBadge";
import { Icon } from "../../components/Icon";
import { PostCard } from "../../components/PostCard";
import { Txt } from "../../components/Txt";
import { useAuth } from "../../auth/AuthContext";
import { forumApi, type Post, type Profile } from "../../api/forum";
import { usePostActions } from "../../hooks/usePostActions";
import { useLang } from "../../i18n/LanguageContext";
import { colors } from "../../theme";

function Stat({ value, label }: { value: number; label: string }) {
  return (
    <View style={{ flex: 1, alignItems: "center", gap: 2 }} accessible accessibilityLabel={`${value} ${label}`}>
      <Txt size={18} weight="bold">{value}</Txt>
      <Txt size={12} color={colors.muted} align="center">{label}</Txt>
    </View>
  );
}

export default function UserProfileScreen() {
  const { id } = useLocalSearchParams<{ id: string }>();
  const { authFetch } = useAuth();
  const { t } = useLang();

  const [profile, setProfile] = useState<Profile | null>(null);
  const [posts, setPosts] = useState<Post[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);
  const [busy, setBusy] = useState(false);

  const load = useCallback(async () => {
    if (!id) return;
    setError(null);
    try {
      const api = forumApi(authFetch);
      const [p, list] = await Promise.all([api.profile(id), api.list("all", id)]);
      setProfile(p);
      setPosts(list);
    } catch (e) {
      setError((e as Error).message);
    } finally {
      setLoading(false);
    }
  }, [authFetch, id]);

  useFocusEffect(
    useCallback(() => {
      load();
    }, [load]),
  );

  // Keep the header and the posts in step when following changes
  function applyFollow(following: boolean) {
    setProfile((p) =>
      p && p.followedByMe !== following
        ? { ...p, followedByMe: following, followerCount: Math.max(0, p.followerCount + (following ? 1 : -1)) }
        : p,
    );
    setPosts((list) => list.map((x) => ({ ...x, followingAuthor: following })));
  }

  const { toggleLike, toggleFollow, remove } = usePostActions({
    setPosts,
    setError,
    onFollowChanged: (_authorId, following) => applyFollow(following),
  });

  async function toggleFollowHeader() {
    if (!profile || busy) return;
    const follow = !profile.followedByMe;
    setBusy(true);
    applyFollow(follow);
    try {
      const api = forumApi(authFetch);
      if (follow) await api.follow(profile.userId);
      else await api.unfollow(profile.userId);
    } catch (e) {
      applyFollow(!follow);
      setError((e as Error).message);
    } finally {
      setBusy(false);
    }
  }

  // Deleting your own post on your own profile lowers the post count
  function removeOwn(p: Post) {
    setProfile((pr) => (pr ? { ...pr, postCount: Math.max(0, pr.postCount - 1), likesReceived: Math.max(0, pr.likesReceived - p.likeCount) } : pr));
    remove(p);
  }

  return (
    <SubScreen title={profile?.displayName ?? t.profile} backLabel={t.back}>
      {error && <ErrorBanner message={error} onRetry={load} />}

      {loading && !profile && <ActivityIndicator color={colors.primary} style={{ marginTop: 32 }} />}

      {profile && (
        <Card style={{ alignItems: "center", gap: 14, paddingVertical: 22 }}>
          <Avatar id={profile.userId} name={profile.displayName} size={76} />
          <View style={{ alignItems: "center", gap: 6 }}>
            <Txt size={20} weight="bold" align="center">{profile.displayName}</Txt>
            {profile.isExpert && <ExpertBadge />}
          </View>

          <View style={{ flexDirection: "row", alignSelf: "stretch", paddingTop: 4 }}>
            <Stat value={profile.followerCount} label={t.followers} />
            <Stat value={profile.followingCount} label={t.followingCount} />
            <Stat value={profile.postCount} label={t.posts} />
            <Stat value={profile.likesReceived} label={t.likesReceived} />
          </View>

          {profile.isMe ? (
            <Txt size={13} color={colors.muted} align="center">{t.thisIsYou}</Txt>
          ) : (
            <View style={{ flexDirection: "row", gap: 10, alignSelf: "stretch" }}>
              <Pressable
                onPress={toggleFollowHeader}
                disabled={busy}
                accessibilityRole="button"
                accessibilityState={{ selected: profile.followedByMe, disabled: busy }}
                style={{
                  flex: 1,
                  height: 44,
                  borderRadius: 12,
                  borderWidth: 1,
                  borderColor: colors.primary,
                  backgroundColor: profile.followedByMe ? "#FFFFFF" : colors.primary,
                  alignItems: "center",
                  justifyContent: "center",
                }}
              >
                <Txt weight="semibold" color={profile.followedByMe ? colors.primary : "#FFFFFF"}>
                  {profile.followedByMe ? t.following : t.follow}
                </Txt>
              </Pressable>
              <Pressable
                onPress={() => router.push({ pathname: "/messages/[id]", params: { id: profile.userId, name: profile.displayName } })}
                accessibilityRole="button"
                style={{
                  flex: 1,
                  height: 44,
                  borderRadius: 12,
                  borderWidth: 1,
                  borderColor: colors.border,
                  backgroundColor: "#FFFFFF",
                  flexDirection: "row",
                  gap: 8,
                  alignItems: "center",
                  justifyContent: "center",
                }}
              >
                <Icon name="comment" size={18} color={colors.text} />
                <Txt weight="semibold">{t.message}</Txt>
              </Pressable>
            </View>
          )}
        </Card>
      )}

      {profile && (
        <>
          <Txt size={16} weight="semibold" accessibilityRole="header">{t.postsBy.replace("{name}", profile.displayName)}</Txt>
          {posts.length === 0 && <Txt color={colors.muted}>{t.noPostsYet}</Txt>}
          {posts.map((p) => (
            <PostCard key={p.id} post={p} onLike={toggleLike} onFollow={toggleFollow} onDelete={removeOwn} linkToAuthor={false} />
          ))}
        </>
      )}
    </SubScreen>
  );
}
