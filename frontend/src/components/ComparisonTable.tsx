import { formatArea, formatPercent } from "@/lib/format";
import type { MethodKey, PlanCalculation } from "@/lib/types";

interface Row {
  label: string;
  hint?: string;
  value: (m: PlanCalculation["comparison"]) => string;
  raw: (m: PlanCalculation["comparison"]) => number | null;
  lowerIsBetter?: boolean;
}

const rows: Row[] = [
  { label: "Kullanılan tabaka", value: (m) => String(m.metrics.sheetCount), raw: (m) => m.metrics.sheetCount, lowerIsBetter: true },
  {
    label: "Toplam kâğıt alanı",
    value: (m) => formatArea(m.metrics.totalSheetAreaMm2),
    raw: (m) => m.metrics.totalSheetAreaMm2,
    lowerIsBetter: true,
  },
  {
    label: "Yerleştirilen poster alanı",
    value: (m) => `${formatArea(m.metrics.placedPieceAreaMm2)} · ${m.metrics.placedPieceCount} parça`,
    raw: () => null,
  },
  {
    label: "Tahmini fire oranı",
    hint: "(toplam tabaka alanı − poster alanı) / toplam tabaka alanı",
    value: (m) => formatPercent(m.metrics.wasteRatio),
    raw: (m) => m.metrics.wasteRatio,
    lowerIsBetter: true,
  },
  {
    label: "Yerleştirilemeyen parça",
    value: (m) => String(m.metrics.unplacedPieceCount),
    raw: (m) => m.metrics.unplacedPieceCount,
    lowerIsBetter: true,
  },
];

export function ComparisonTable({ result, selected }: { result: PlanCalculation; selected: MethodKey }) {
  const cols = [result.comparison, result.recommended];
  return (
    <table className="w-full text-sm">
      <thead>
        <tr className="border-b border-slate-200 text-left text-xs uppercase tracking-wide text-slate-500">
          <th className="py-2 pr-2 font-medium">Metrik</th>
          {cols.map((c) => (
            <th key={c.method} className={`px-2 py-2 text-right font-medium ${c.method === selected ? "text-indigo-700" : ""}`}>
              {c.method === "onerilen" ? "Önerilen" : "Karşılaştırma"}
            </th>
          ))}
        </tr>
      </thead>
      <tbody>
        {rows.map((row) => {
          const a = row.raw(cols[0]);
          const b = row.raw(cols[1]);
          const better = (v: number | null, other: number | null) =>
            row.lowerIsBetter && v !== null && other !== null && v < other;
          return (
            <tr key={row.label} className="border-b border-slate-100 last:border-0">
              <th scope="row" className="py-2 pr-2 text-left font-normal text-slate-700">
                {row.label}
                {row.hint && <span className="block text-xs text-slate-400">{row.hint}</span>}
              </th>
              {cols.map((c, i) => {
                const isBetter = better(i === 0 ? a : b, i === 0 ? b : a);
                return (
                  <td
                    key={c.method}
                    className={`px-2 py-2 text-right tabular-nums ${isBetter ? "font-semibold text-emerald-700" : "text-slate-900"} ${
                      c.method === selected ? "bg-indigo-50/60" : ""
                    }`}
                  >
                    {row.value(c)}
                  </td>
                );
              })}
            </tr>
          );
        })}
      </tbody>
    </table>
  );
}

export function SavingsSummary({ result }: { result: PlanCalculation }) {
  const s = result.summary;
  if (s.savingsPercent === null) {
    return (
      <div className="rounded-lg border border-amber-200 bg-amber-50 px-4 py-3 text-sm text-amber-900">
        <p className="font-semibold">Malzeme tasarrufu gösterilmiyor</p>
        <p className="mt-1">{s.savingsUnavailableReason}</p>
      </div>
    );
  }

  const pct = new Intl.NumberFormat("tr-TR", { maximumFractionDigits: 2 }).format(Math.abs(s.savingsPercent));
  if (s.savingsPercent > 0) {
    return (
      <div className="rounded-lg border border-emerald-200 bg-emerald-50 px-4 py-3 text-sm text-emerald-900">
        <p className="text-lg font-semibold">%{pct} daha az kâğıt</p>
        <p className="mt-1">
          Önerilen yöntem bu siparişlerde {s.sheetDifference} tabaka daha az kullandı. İki yöntem de aynı parçaları
          yerleştirdi.
        </p>
      </div>
    );
  }
  if (s.savingsPercent < 0) {
    return (
      <div className="rounded-lg border border-amber-200 bg-amber-50 px-4 py-3 text-sm text-amber-900">
        <p className="text-lg font-semibold">Önerilen yöntem %{pct} daha fazla kâğıt kullandı</p>
        <p className="mt-1">
          Bu veri setinde CSV sırası daha verimli sonuç verdi ({Math.abs(s.sheetDifference)} tabaka fark). Alana göre
          sıralama her veri setinde daha iyi sonuç vermez.
        </p>
      </div>
    );
  }
  return (
    <div className="rounded-lg border border-slate-200 bg-slate-50 px-4 py-3 text-sm text-slate-800">
      <p className="text-lg font-semibold">Fark yok</p>
      <p className="mt-1">İki yöntem aynı miktarda kâğıt kullandı; bu veri setinde sıralama değişikliği fark yaratmadı.</p>
    </div>
  );
}
