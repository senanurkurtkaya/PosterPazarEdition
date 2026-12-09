// Backend DTO'larının TypeScript karşılıkları (ASP.NET Core camelCase JSON).

export interface PlanSettings {
  sheetWidthMm: number;
  sheetHeightMm: number;
  marginMm: number;
  gapMm: number;
}

export interface OrderLine {
  rowNumber: number;
  orderNumber: string;
  widthMm: number;
  heightMm: number;
  quantity: number;
  allowRotation: boolean;
}

export interface CsvRowError {
  rowNumber: number | null;
  column: string | null;
  message: string;
}

export interface FieldError {
  field: string;
  message: string;
}

export interface ParseResponse {
  orders: OrderLine[];
  errors: CsvRowError[];
  totalPieces: number;
  isValid: boolean;
}

export interface Placement {
  pieceId: string;
  orderNumber: string;
  xMm: number;
  yMm: number;
  widthMm: number;
  heightMm: number;
  rotated: boolean;
}

export interface Sheet {
  index: number;
  widthMm: number;
  heightMm: number;
  placedAreaMm2: number;
  placements: Placement[];
}

export interface UnplacedOrder {
  orderNumber: string;
  widthMm: number;
  heightMm: number;
  pieceCount: number;
  reason: string;
}

export interface Metrics {
  sheetCount: number;
  totalSheetAreaMm2: number;
  placedPieceAreaMm2: number;
  wasteRatio: number | null;
  placedPieceCount: number;
  unplacedPieceCount: number;
}

export type MethodKey = "karsilastirma" | "onerilen";

export interface MethodResult {
  method: MethodKey;
  title: string;
  description: string;
  metrics: Metrics;
  sheets: Sheet[];
  unplaced: UnplacedOrder[];
}

export interface ComparisonSummary {
  samePlacedPieces: boolean;
  sheetDifference: number;
  savingsPercent: number | null;
  savingsUnavailableReason: string | null;
}

export interface PlanCalculation {
  settings: PlanSettings;
  usableWidthMm: number;
  usableHeightMm: number;
  orderCount: number;
  pieceCount: number;
  comparison: MethodResult;
  recommended: MethodResult;
  summary: ComparisonSummary;
}

export interface SavedPlan {
  id: string;
  name: string;
  createdAt: string;
  settings: PlanSettings;
  csvContent: string;
  orders: OrderLine[];
  result: PlanCalculation;
}

export interface SavedPlanSummary {
  id: string;
  name: string;
  createdAt: string;
  settings: PlanSettings;
  orderCount: number;
  pieceCount: number;
  comparisonSheetCount: number;
  recommendedSheetCount: number;
  unplacedPieceCount: number;
}

export interface SampleInfo {
  id: string;
  title: string;
  description: string;
  fileName: string;
}

export interface ValidationFailure {
  message: string;
  csvErrors: CsvRowError[];
  settingErrors: FieldError[];
}

export function methodOf(result: PlanCalculation, key: MethodKey): MethodResult {
  return key === "onerilen" ? result.recommended : result.comparison;
}
