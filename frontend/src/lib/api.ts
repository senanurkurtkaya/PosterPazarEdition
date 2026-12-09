import type {
  ParseResponse,
  PlanCalculation,
  PlanSettings,
  SampleInfo,
  SavedPlan,
  SavedPlanSummary,
  ValidationFailure,
} from "./types";

export class ApiError extends Error {
  constructor(
    message: string,
    public readonly status: number,
    public readonly validation?: ValidationFailure,
  ) {
    super(message);
  }
}

const UNREACHABLE =
  "Sunucuya ulaşılamadı. Backend API'nin (varsayılan: http://localhost:5080) ve veritabanının çalıştığından emin olun.";

async function request<T>(path: string, init?: RequestInit): Promise<T> {
  let response: Response;
  try {
    response = await fetch(path, {
      ...init,
      headers: { "Content-Type": "application/json", ...(init?.headers ?? {}) },
      cache: "no-store",
    });
  } catch {
    throw new ApiError(UNREACHABLE, 0);
  }

  if (response.status === 204) {
    return undefined as T;
  }

  const text = await response.text();
  let body: unknown = null;
  try {
    body = text ? JSON.parse(text) : null;
  } catch {
    body = null;
  }

  if (!response.ok) {
    if (response.status >= 500 && body === null) {
      throw new ApiError(UNREACHABLE, response.status);
    }
    const b = body as Partial<ValidationFailure> | null;
    if (response.status === 400 && b && (b.csvErrors || b.settingErrors)) {
      throw new ApiError(b.message ?? "Girdiler geçersiz.", 400, {
        message: b.message ?? "",
        csvErrors: b.csvErrors ?? [],
        settingErrors: b.settingErrors ?? [],
      });
    }
    const message = (b as { message?: string } | null)?.message;
    throw new ApiError(
      message ?? (response.status >= 500 ? "Sunucuda beklenmeyen bir hata oluştu. Lütfen tekrar deneyin." : `İstek başarısız oldu (HTTP ${response.status}).`),
      response.status,
    );
  }

  return body as T;
}

export const api = {
  config: () => request<{ allowDelete: boolean }>("/api/config"),
  samples: () => request<SampleInfo[]>("/api/samples"),
  async sampleCsv(id: string): Promise<string> {
    let response: Response;
    try {
      response = await fetch(`/api/samples/${encodeURIComponent(id)}`, { cache: "no-store" });
    } catch {
      throw new ApiError(UNREACHABLE, 0);
    }
    if (!response.ok) throw new ApiError("Örnek dosya yüklenemedi.", response.status);
    return response.text();
  },
  parse: (csvContent: string) =>
    request<ParseResponse>("/api/orders/parse", { method: "POST", body: JSON.stringify({ csvContent }) }),
  calculate: (csvContent: string, settings: PlanSettings) =>
    request<PlanCalculation>("/api/plans/calculate", {
      method: "POST",
      body: JSON.stringify({ csvContent, settings }),
    }),
  save: (name: string, csvContent: string, settings: PlanSettings) =>
    request<SavedPlan>("/api/plans", { method: "POST", body: JSON.stringify({ name, csvContent, settings }) }),
  list: () => request<SavedPlanSummary[]>("/api/plans"),
  get: (id: string) => request<SavedPlan>(`/api/plans/${encodeURIComponent(id)}`),
  remove: (id: string) => request<void>(`/api/plans/${encodeURIComponent(id)}`, { method: "DELETE" }),
};
