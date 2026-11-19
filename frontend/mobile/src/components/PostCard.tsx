// One post in the Community feed or on a profile.
// Tapping the author's avatar or name opens their profile (followers, posts, Message button).
import { Pressable, View } from "react-native";
import { router } from "expo-router";
import { Avatar } from "./Avatar";
import { Card } from "./Card";
import { ExpertBadge } from "./ExpertBadge";
import { Icon } from "./Icon";
import { Txt } from "./Txt";
import type { Post } from "../api/forum";
import { timeAgo, useLang } from "../i18n/LanguageContext";
import { colors, radius } from "../theme";

interface Props {
  post: Post;
  onLike: (p: Post) => void;
  onFollow: (p: Post) => void;
  onDelete: (p: Post) => void;
  // False on the author's own profile page (no point opening the page you are on)
  linkToAuthor?: boolean;
}

export function PostCard({ post: p, onLike, onFollow, onDelete, linkToAuthor = true }: Props) {
  const { t, lang } = useLang();

  const openAuthor = () => router.push({ pathname: "/user/[id]", params: { id: p.authorId } });

  return (
    <Card>
      <View style={{ flexDirection: "row", alignItems: "center", gap: 10 }}>
        <Pressable
          onPress={openAuthor}
          disabled={!linkToAuthor}
          accessibilityRole="link"
          accessibilityLabel={`${t.viewProfile}: ${p.authorName}`}
          style={{ flex: 1, flexDirection: "row", alignItems: "center", gap: 10 }}
        >
          <Avatar id={p.authorId} name={p.authorName} />
          <View style={{ flex: 1, gap: 2 }}>
            <View style={{ flexDirection: "row", alignItems: "center", gap: 6, flexWrap: "wrap" }}>
              <Txt weight="semibold">{p.authorName}</Txt>
              {p.isExpert && <ExpertBadge />}
            </View>
            <Txt size={12} color={colors.muted}>{timeAgo(p.createdAt, t, lang)}</Txt>
          </View>
        </Pressable>

        {p.isMine ? (
          <Txt size={12} weight="semibold" color={colors.muted}>{t.you}</Txt>
        ) : (
          <Pressable
            accessibilityRole="button"
            accessibilityState={{ selected: p.followingAuthor }}
            onPress={() => onFollow(p)}
            style={{
              height: 32,
              paddingHorizontal: 12,
              borderRadius: radius.pill,
              borderWidth: 1,
              borderColor: colors.primary,
              backgroundColor: p.followingAuthor ? colors.primary : "#FFFFFF",
              justifyContent: "center",
            }}
          >
            <Txt size={12} weight="semibold" color={p.followingAuthor ? "#FFFFFF" : colors.primary}>
              {p.followingAuthor ? t.following : t.follow}
            </Txt>
          </Pressable>
        )}
      </View>

      <Txt style={{ lineHeight: 21 }}>{p.content}</Txt>

      <View style={{ flexDirection: "row", alignItems: "center", gap: 18 }}>
        <Pressable
          accessibilityRole="button"
          accessibilityLabel={p.likedByMe ? t.unlike : t.like}
          accessibilityState={{ selected: p.likedByMe }}
          onPress={() => onLike(p)}
          style={{ height: 36, flexDirection: "row", alignItems: "center", gap: 6, paddingHorizontal: 6 }}
        >
          <Icon name="heart" size={20} color={p.likedByMe ? colors.danger : colors.muted} fill={p.likedByMe ? "#E53935" : "none"} />
          <Txt size={13} weight="semibold" color={p.likedByMe ? colors.danger : colors.muted}>{p.likeCount}</Txt>
        </Pressable>

        {/* Ask the author directly, e.g. a care tip about the plant in the post */}
        {!p.isMine && (
          <Pressable
            accessibilityRole="button"
            accessibilityLabel={`${t.message} ${p.authorName}`}
            onPress={() => router.push({ pathname: "/messages/[id]", params: { id: p.authorId, name: p.authorName } })}
            style={{ height: 36, flexDirection: "row", alignItems: "center", gap: 6, paddingHorizontal: 6 }}
          >
            <Icon name="comment" size={19} color={colors.muted} />
            <Txt size={13} weight="semibold" color={colors.muted}>{t.message}</Txt>
          </Pressable>
        )}

        <View style={{ flex: 1 }} />
        {p.isMine && (
          <Pressable accessibilityRole="button" onPress={() => onDelete(p)} style={{ height: 36, paddingHorizontal: 6, justifyContent: "center" }}>
            <Txt size={13} weight="semibold" color={colors.danger}>{t.deletePost}</Txt>
          </Pressable>
        )}
      </View>
    </Card>
  );
}
