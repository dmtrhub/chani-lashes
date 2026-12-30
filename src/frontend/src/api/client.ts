import type { ProblemDetails } from "./types";

const apiBaseUrl = (import.meta.env.VITE_API_BASE_URL ?? "http://localhost:5187").replace(/\/$/, "");

export class ApiError extends Error {
  constructor(
    public readonly status: number,
    message: string,
    public readonly validationMessages: string[] = [],
  ) {
    super(message);
    this.name = "ApiError";
  }
}

export async function apiRequest<T>(path: string, init?: RequestInit): Promise<T> {
  const response = await fetch(`${apiBaseUrl}${path}`, {
    ...init,
    credentials: "include",
    headers: {
      "Content-Type": "application/json",
      ...init?.headers,
    },
  });

  if (!response.ok) {
    let problem: ProblemDetails | undefined;
    try {
      problem = (await response.json()) as ProblemDetails;
    } catch {
      throw new ApiError(response.status, "Došlo je do greške. Pokušajte ponovo.");
    }

    const validationMessages = Object.values(problem.errors ?? {}).flat();
    throw new ApiError(
      response.status,
      validationMessages[0] ?? problem.detail ?? problem.title ?? "Došlo je do greške. Pokušajte ponovo.",
      validationMessages,
    );
  }

  if (response.status === 204) return undefined as T;
  return (await response.json()) as T;
}
