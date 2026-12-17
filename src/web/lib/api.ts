export type RecommendationRequest = {
  query: string;
  maxBudgetRappen: number | null;
};

type GiftIntent = {
  recipient: string | null;
  occasion: string | null;
  interests: string[];
  preferences: string[];
  exclusions: string[];
  possessions: string[];
  maxBudgetRappen: number | null;
  suggestedBudgetRappen: number | null;
  searchTerms: string[];
  characteristics: string[];
  language: string;
};

type Product = {
  id: string;
  title: string;
  brand: string | null;
  category: string;
  description: string;
  priceRappen: number | null;
  currency: "CHF" | null;
  priceObservedAt: string | null;
  availability: "available" | "unavailable" | "unknown";
  provider: string;
  updatedAt: string;
  retailerUrl: string | null;
  imageUrl: string | null;
  isDemo: boolean;
};

export type RecommendationItem = {
  product: Product;
  outcome: "recommend" | "caution" | "reject";
  reason: string;
  headline: string | null;
  caution: string | null;
};

type RecommendationStatus = "results" | "noMatch" | "clarify" | "degraded";

export type RecommendationResponse = {
  status: RecommendationStatus;
  intent: GiftIntent;
  items: RecommendationItem[];
  excludedCount: number;
  isDemo: boolean;
  question: string | null;
  reason: string | null;
};

const recommendationStatuses: RecommendationStatus[] = ["results", "noMatch", "clarify", "degraded"];

class ApiProblem extends Error {
  readonly status: number;
  readonly code?: string;

  constructor(status: number, code?: string) {
    super("API request failed");
    this.status = status;
    this.code = code;
  }
}

async function requestJson<T>(path: string, options: RequestInit): Promise<T> {
  const response = await fetch(`/api/v1${path}`, { ...options, cache: "no-store" });
  if (!response.ok) {
    const problem = response.headers.get("content-type")?.includes("application/problem+json")
      ? await response.json().catch(() => null)
      : null;
    throw new ApiProblem(response.status, typeof problem?.code === "string" ? problem.code : undefined);
  }
  return response.json();
}

export async function requestRecommendations(input: RecommendationRequest, signal: AbortSignal) {
  const result = await requestJson<RecommendationResponse>("/recommendations", {
    method: "POST",
    headers: { "content-type": "application/json" },
    body: JSON.stringify(input),
    signal,
  });
  if (!recommendationStatuses.includes(result?.status) || !result.intent ||
    !Array.isArray(result.items) || result.items.length > 6) {
    throw new Error("Unexpected recommendation response");
  }
  return result;
}

export function recommendationErrorMessage(error: unknown) {
  if (error instanceof ApiProblem) {
    if (error.status === 400 || error.code === "invalid_request") {
      return "Prüfe deine Beschreibung und dein Budget und versuch es erneut.";
    }
    if (error.status === 429) return "Zu viele Anfragen auf einmal. Warte kurz und versuch es erneut.";
    if (error.status === 503 || error.code === "catalog_unavailable") {
      return "Der Katalog ist gerade nicht erreichbar. Versuch es gleich noch einmal.";
    }
  }
  return "Die Suche ist gerade fehlgeschlagen. Prüfe deine Verbindung oder versuch es erneut.";
}
