import { apiRequest } from "./client";
import type { AdminSession } from "./types";

export const authApi = {
  login: (username: string, password: string) =>
    apiRequest<AdminSession>("/api/admin/auth/login", {
      method: "POST",
      body: JSON.stringify({ username, password }),
    }),
  session: () => apiRequest<AdminSession>("/api/admin/auth/me"),
  logout: () => apiRequest<void>("/api/admin/auth/logout", { method: "POST" }),
};
