"use client";

import Link from "next/link";
import { useEffect, useState } from "react";
import { Alert, Spinner, buttonClass } from "@/components/ui";
import { api } from "@/lib/api";
import { formatDate, formatSize } from "@/lib/format";
import type { SavedPlanSummary } from "@/lib/types";

export function SavedPlansList() {
  const [plans, setPlans] = useState<SavedPlanSummary[] | null>(null);
  const [error, setError] = useState<string | null>(null);
  const [deleting, setDeleting] = useState<string | null>(null);
  const [allowDelete, setAllowDelete] = useState(false);

  useEffect(() => {
    api
      .list()
      .then(setPlans)
      .catch((e: unknown) => setError(e instanceof Error ? e.message : "Planlar yüklenemedi."));
    // Canlı demoda silme kapatılabilir; ayar okunamazsa düğme gizli kalır.
    api
      .config()
      .then((c) => setAllowDelete(c.allowDelete))
      .catch(() => setAllowDelete(false));
  }, []);

  async function remove(plan: SavedPlanSummary) {
    if (!window.confirm(`“${plan.name}” planı silinsin mi? Bu işlem geri alınamaz.`)) return;
    setDeleting(plan.id);
    try {
      await api.remove(plan.id);
      setPlans((ps) => ps?.filter((p) => p.id !== plan.id) ?? null);
    } catch (e) {
      setError(e instanceof Error ? e.message : "Plan silinemedi.");
    } finally {
      setDeleting(null);
    }
  }

  return (
    <div className="space-y-6">
      <div className="flex flex-wrap items-end justify-between gap-3">
        <div>
          <h1 className="text-2xl font-bold text-slate-900">Kayıtlı Planlar</h1>
          <p className="mt-1 text-sm text-slate-600">Kaydettiğiniz planları yeniden açabilir ve yazdırabilirsiniz.</p>
        </div>
        <Link href="/" className={buttonClass.primary}>
          Yeni plan oluştur
        </Link>
      </div>

      {error && <Alert tone="error" title="Bir sorun oluştu">{error}</Alert>}
      {!plans && !error && <Spinner label="Planlar yükleniyor…" />}
      {plans && plans.length === 0 && (
        <div className="rounded-xl border border-dashed border-slate-300 bg-white p-10 text-center text-sm text-slate-600">
          Henüz kayıtlı plan yok. Bir plan oluşturduktan sonra Plan Sonucu ekranından adıyla kaydedebilirsiniz.
        </div>
      )}
      {plans && plans.length > 0 && (
        <div className="overflow-x-auto rounded-xl border border-slate-200 bg-white shadow-sm">
          <table className="w-full text-sm">
            <thead className="bg-slate-50 text-left text-xs uppercase tracking-wide text-slate-500">
              <tr>
                <th className="px-4 py-3 font-medium">Plan</th>
                <th className="px-4 py-3 font-medium">Tabaka</th>
                <th className="px-4 py-3 text-right font-medium">Sipariş / parça</th>
                <th className="px-4 py-3 text-right font-medium">Tabaka (karş. → öner.)</th>
                <th className="px-4 py-3 text-right font-medium">Sığmayan</th>
                <th className="px-4 py-3" />
              </tr>
            </thead>
            <tbody>
              {plans.map((p) => (
                <tr key={p.id} className="border-t border-slate-100">
                  <td className="px-4 py-3">
                    <Link href={`/planlar/${p.id}`} className="font-semibold text-indigo-700 hover:underline">
                      {p.name}
                    </Link>
                    <div className="text-xs text-slate-500">{formatDate(p.createdAt)}</div>
                  </td>
                  <td className="px-4 py-3 text-slate-700">
                    {formatSize(p.settings.sheetWidthMm, p.settings.sheetHeightMm)}
                    <div className="text-xs text-slate-500">
                      pay {p.settings.marginMm} mm · boşluk {p.settings.gapMm} mm
                    </div>
                  </td>
                  <td className="px-4 py-3 text-right tabular-nums">
                    {p.orderCount} / {p.pieceCount}
                  </td>
                  <td className="px-4 py-3 text-right tabular-nums">
                    {p.comparisonSheetCount} → <strong>{p.recommendedSheetCount}</strong>
                  </td>
                  <td className={`px-4 py-3 text-right tabular-nums ${p.unplacedPieceCount ? "text-red-700" : ""}`}>
                    {p.unplacedPieceCount}
                  </td>
                  <td className="px-4 py-3 text-right">
                    <div className="flex justify-end gap-2">
                      <Link href={`/planlar/${p.id}`} className={buttonClass.secondary}>
                        Aç
                      </Link>
                      {allowDelete && (
                        <button type="button" className={buttonClass.danger} disabled={deleting === p.id} onClick={() => remove(p)}>
                          Sil
                        </button>
                      )}
                    </div>
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}
    </div>
  );
}
