// Calls to the Identity service (services/identity)
import { API_URL } from "./config";
import { requestJson, type AuthFetch } from "./http";

export type Role = "User" | "Expert" | "Admin";

export interface UserInfo {
  id: string;
  email: string;
  displayName: string;
  role: Role;
}

export interface AuthResponse {
  accessToken: string;
  refreshToken: string;
  expiresAt: string;
  user: UserInfo;
}

export function login(email: string, password: string) {
  return requestJson<AuthResponse>(`${API_URL}/api/auth/login`, {
    method: "POST",
    body: JSON.stringify({ email, password }),
  });
}

export function register(displayName: string, email: string, password: string) {
  return requestJson<AuthResponse>(`${API_URL}/api/auth/register`, {
    method: "POST",
    body: JSON.stringify({ displayName, email, password }),
  });
}

// Use the refresh token to get a new pair of tokens when the access token expires
export function refresh(refreshToken: string) {
  return requestJson<AuthResponse>(`${API_URL}/api/auth/refresh`, {
    method: "POST",
    body: JSON.stringify({ refreshToken }),
  });
}

export function logout(refreshToken: string) {
  return requestJson<void>(`${API_URL}/api/auth/logout`, {
    method: "POST",
    body: JSON.stringify({ refreshToken }),
  });
}

// Forgot password step 1: request a 6-digit code by email
export function forgotPassword(email: string) {
  return requestJson<{ message: string }>(`${API_URL}/api/auth/forgot-password`, {
    method: "POST",
    body: JSON.stringify({ email }),
  });
}

// Forgot password step 2: code + new password. Correct code -> the server returns tokens (logs in)
export function resetPassword(email: string, code: string, newPassword: string) {
  return requestJson<AuthResponse>(`${API_URL}/api/auth/reset-password`, {
    method: "POST",
    body: JSON.stringify({ email, code, newPassword }),
  });
}

// Change password (needs login). The server returns new tokens and logs out other devices
export function changePassword(authFetch: AuthFetch, currentPassword: string, newPassword: string) {
  return authFetch<AuthResponse>(`${API_URL}/api/auth/password`, {
    method: "PUT",
    body: JSON.stringify({ currentPassword, newPassword }),
  });
}
