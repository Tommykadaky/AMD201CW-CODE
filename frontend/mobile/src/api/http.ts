// Shared API call helper: adds headers and turns error replies into readable messages
export class ApiError extends Error {
  constructor(message: string, public status: number) {
    super(message);
  }
}

// No answer within 15 seconds -> report an error instead of spinning forever
const TIMEOUT_MS = 15_000;
// AI Assistant only: the AI model can take 20-40 seconds to answer, so wait longer.
// Matched by path (not by AI_URL) so it also works when every URL is the API Gateway.
const AI_TIMEOUT_MS = 90_000;

export async function requestJson<T>(url: string, options: RequestInit = {}): Promise<T> {
  const controller = new AbortController();
  const timer = setTimeout(() => controller.abort(), url.includes("/api/ai/") ? AI_TIMEOUT_MS : TIMEOUT_MS);
  let res: Response;
  try {
    res = await fetch(url, {
      ...options,
      signal: controller.signal,
      headers: { "Content-Type": "application/json", ...options.headers },
    });
  } catch {
    const host = url.split("/").slice(0, 3).join("/");
    throw new ApiError(`Can't reach the server at ${host}. Check that the service is running.`, 0);
  } finally {
    clearTimeout(timer);
  }

  if (!res.ok) {
    let message = `Request failed (${res.status}).`;
    try {
      const body = await res.json();
      if (body?.message) message = body.message;
      else if (body?.errors) message = Object.values(body.errors as Record<string, string[]>).flat().join(" ");
    } catch {
      // The body is not JSON
    }
    throw new ApiError(message, res.status);
  }

  if (res.status === 204) return undefined as T;
  return (await res.json()) as T;
}

// API call helper for logged-in calls, provided by AuthContext (adds the token and renews it)
export type AuthFetch = <T>(url: string, options?: RequestInit) => Promise<T>;
