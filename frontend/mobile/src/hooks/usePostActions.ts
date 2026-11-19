// Like / follow / delete for a list of posts, shared by the Community feed and the profile page.
// The screen updates at once; if the server call fails, the change is undone and the error shown.
import type { Dispatch, SetStateAction } from "react";
import { useAuth } from "../auth/AuthContext";
import { forumApi, type Post } from "../api/forum";

interface Options {
  setPosts: Dispatch<SetStateAction<Post[]>>;
  setError: (message: string) => void;
  // Called after a follow change succeeds (e.g. hide posts on the Following tab, update the follower count)
  onFollowChanged?: (authorId: string, following: boolean) => void;
}

export function usePostActions({ setPosts, setError, onFollowChanged }: Options) {
  const { authFetch } = useAuth();
  const api = forumApi(authFetch);

  const patchPost = (id: string, change: Partial<Post>) =>
    setPosts((list) => list.map((p) => (p.id === id ? { ...p, ...change } : p)));

  async function toggleLike(p: Post) {
    const liked = !p.likedByMe;
    patchPost(p.id, { likedByMe: liked, likeCount: p.likeCount + (liked ? 1 : -1) });
    try {
      patchPost(p.id, liked ? await api.like(p.id) : await api.unlike(p.id));
    } catch (e) {
      patchPost(p.id, { likedByMe: p.likedByMe, likeCount: p.likeCount });
      setError((e as Error).message);
    }
  }

  // Applies to every post by the same author
  async function toggleFollow(p: Post) {
    const follow = !p.followingAuthor;
    const setFor = (value: boolean) =>
      setPosts((list) => list.map((x) => (x.authorId === p.authorId ? { ...x, followingAuthor: value } : x)));
    setFor(follow);
    try {
      if (follow) await api.follow(p.authorId);
      else await api.unfollow(p.authorId);
      onFollowChanged?.(p.authorId, follow);
    } catch (e) {
      setFor(!follow);
      setError((e as Error).message);
    }
  }

  async function remove(p: Post) {
    let before: Post[] = [];
    setPosts((list) => {
      before = list;
      return list.filter((x) => x.id !== p.id);
    });
    try {
      await api.remove(p.id);
    } catch (e) {
      setPosts(before);
      setError((e as Error).message);
    }
  }

  return { toggleLike, toggleFollow, remove };
}
