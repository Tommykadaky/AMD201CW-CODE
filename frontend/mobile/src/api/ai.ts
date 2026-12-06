// Calls to the AI Assistant service (services/ai-assistant)
import { AI_URL } from "./config";
import type { AuthFetch } from "./http";

export type AiMode = "care" | "fengshui";

export interface ChatTurn {
  role: "user" | "assistant";
  content: string;
}

export const aiApi = (authFetch: AuthFetch) => ({
  // Send the whole chat history (the service stores nothing); the last message is the user's
  chat: (mode: AiMode, messages: ChatTurn[]) =>
    authFetch<{ reply: string }>(`${AI_URL}/api/ai/chat`, {
      method: "POST",
      body: JSON.stringify({ mode, messages }),
    }),
});
