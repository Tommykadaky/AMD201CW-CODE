// Calls to the Forum service (services/forum): posts, likes, follows, profiles and private messages
import { FORUM_URL } from "./config";
import type { AuthFetch } from "./http";

export type PostFilter = "all" | "experts" | "following";

export interface Post {
  id: string;
  authorId: string;
  authorName: string;
  isExpert: boolean;
  isMine: boolean;
  followingAuthor: boolean;
  content: string;
  createdAt: string;
  likeCount: number;
  likedByMe: boolean;
}

export interface LikeResult {
  likeCount: number;
  likedByMe: boolean;
}

export interface Profile {
  userId: string;
  displayName: string;
  isExpert: boolean;
  isMe: boolean;
  followedByMe: boolean;
  followerCount: number;
  followingCount: number;
  postCount: number;
  likesReceived: number;
}

export interface Message {
  id: string;
  fromMe: boolean;
  content: string;
  createdAt: string;
}

export interface Conversation {
  otherUserId: string;
  otherName: string;
  otherIsExpert: boolean;
  lastMessage: string;
  lastAt: string;
  lastFromMe: boolean;
  unreadCount: number;
}

const base = `${FORUM_URL}/api/forum`;

export const forumApi = (authFetch: AuthFetch) => ({
  // Feed. Pass authorId to get only one user's posts (used on their profile).
  list: (filter: PostFilter, authorId?: string) =>
    authFetch<Post[]>(`${base}/posts?filter=${filter}${authorId ? `&authorId=${authorId}` : ""}`),

  create: (content: string) => authFetch<Post>(`${base}/posts`, { method: "POST", body: JSON.stringify({ content }) }),

  remove: (postId: string) => authFetch<void>(`${base}/posts/${postId}`, { method: "DELETE" }),

  like: (postId: string) => authFetch<LikeResult>(`${base}/posts/${postId}/like`, { method: "POST" }),

  unlike: (postId: string) => authFetch<LikeResult>(`${base}/posts/${postId}/like`, { method: "DELETE" }),

  follow: (userId: string) => authFetch<void>(`${base}/follows/${userId}`, { method: "POST" }),

  unfollow: (userId: string) => authFetch<void>(`${base}/follows/${userId}`, { method: "DELETE" }),

  // Profiles
  profile: (userId: string) => authFetch<Profile>(`${base}/users/${userId}`),

  // Private messages
  conversations: () => authFetch<Conversation[]>(`${base}/messages`),

  unreadCount: () => authFetch<{ count: number }>(`${base}/messages/unread-count`),

  thread: (userId: string) => authFetch<Message[]>(`${base}/messages/${userId}`),

  send: (userId: string, content: string) =>
    authFetch<Message>(`${base}/messages/${userId}`, { method: "POST", body: JSON.stringify({ content }) }),
});
