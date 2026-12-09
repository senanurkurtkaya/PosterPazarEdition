import type { ParseResponse, PlanCalculation, PlanSettings } from "./types";

/** Hesaplanmış bir planın, hesaplandığı andaki girdileriyle birlikte saklanan hali. */
export interface ComputedPlan {
  csvContent: string;
  sourceName: string;
  settings: PlanSettings;
  result: PlanCalculation;
}

/** Kaydedilmemiş çalışma taslağı. Sekme kapanana kadar sessionStorage'da tutulur. */
export interface Draft {
  csvContent: string;
  sourceName: string;
  settings: PlanSettings;
  parse: ParseResponse | null;
  computed: ComputedPlan | null;
}

const KEY = "baski-planlayici:taslak";

export const DEFAULT_SETTINGS: PlanSettings = { sheetWidthMm: 700, sheetHeightMm: 1000, marginMm: 10, gapMm: 5 };

export function readDraft(): Draft | null {
  try {
    const raw = sessionStorage.getItem(KEY);
    return raw ? (JSON.parse(raw) as Draft) : null;
  } catch {
    return null;
  }
}

export function writeDraft(draft: Draft) {
  try {
    sessionStorage.setItem(KEY, JSON.stringify(draft));
  } catch {
    // Depolama kapalıysa veya doluysa taslak yalnızca bu sayfada kalır.
  }
}
