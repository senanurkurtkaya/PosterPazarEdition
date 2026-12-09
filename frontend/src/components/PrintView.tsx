"use client";

import { useSearchParams } from "next/navigation";
import { use, useEffect, useState } from "react";
import { browser } from "react-dom";
import { SheetPreview } from "@/components/SheetPreview";
import { Alert, Spinner, buttonClass } from "@/components/ui";
import { api } from "@/lib/api";
import { readDraft } from "@/lib/draft";
import { formatArea, formatDate, formatMm, formatPercent, formatSize } from "@/lib/format";
import { methodOf, type MethodKey, type PlanCalculation } from "@/lib/types";

interface Printable {
  name: string;
  createdAt: string | null;
  result: PlanCalculation;
}

export function PrintView() {
  use(browser("Yazdırma görünümü taslağı sessionStorage'dan okuyabilir."));
  const params = useSearchParams();
  const planId = params.get("plan");
  const method: MethodKey = params.get("yontem") === "karsilastirma" ? "karsilastirma" : "onerilen";

  const [draftData] = useState<Printable | null>(() => {
    if (planId) return null;
    const c = readDraft()?.computed;
    return c ? { name: `Kaydedilmemiş plan (${c.sourceName || "CSV"})`, createdAt: null, result: c.result } : null;
  });
  const [loaded, setLoaded] = useState<Printable | null>(null);
  const [error, setError] = useState<string | null>(null);

  useEffect(() => {
    if (!planId) return;
    api
      .get(planId)
      .then((p) => setLoaded({ name: p.name, createdAt: p.createdAt, result: p.result }))
      .catch((e: unknown) => setError(e instanceof Error ? e.message : "Plan yüklenemedi."));
  }, [planId]);

  const data = planId ? loaded : draftData;
  if (error) return <Alert tone="error" title="Plan açılamadı">{error}</Alert>;
  if (!data && planId) return <Spinner label="Plan yükleniyor…" />;
  if (!data) return <Alert tone="warning" title="Yazdırılacak plan bulunamadı">Önce bir plan oluşturun veya kayıtlı bir planı açın.</Alert>;

  const r = data.result;
  const m = methodOf(r, method);
  const s = r.settings;

  return (
    <article className="mx-auto max-w-[190mm] space-y-6 bg-white text-slate-900 print:max-w-none">
      <div className="flex items-center justify-between gap-3 print:hidden">
        <p className="text-sm text-slate-600">Tarayıcının yazdırma penceresinde hedef olarak “PDF olarak kaydet”i seçebilirsiniz.</p>
        <button type="button" className={buttonClass.primary} onClick={() => window.print()}>
          Yazdır / PDF olarak kaydet
        </button>
      </div>

      <header className="border-b border-slate-300 pb-4">
        <p className="text-xs uppercase tracking-wide text-slate-500">Baskı Planlayıcısı · Kesim ve yerleşim föyü</p>
        <h1 className="text-2xl font-bold">{data.name}</h1>
        <p className="text-sm text-slate-700">
          {m.title} — {m.description}
          {data.createdAt && <> · Kayıt: {formatDate(data.createdAt)}</>}
        </p>
        <dl className="mt-3 grid grid-cols-2 gap-x-6 gap-y-1 text-sm sm:grid-cols-4">
          <div><dt className="text-slate-500">Tabaka</dt><dd className="font-medium">{formatSize(s.sheetWidthMm, s.sheetHeightMm)}</dd></div>
          <div><dt className="text-slate-500">Kenar payı / boşluk</dt><dd className="font-medium">{formatMm(s.marginMm)} / {formatMm(s.gapMm)} mm</dd></div>
          <div><dt className="text-slate-500">Tabaka sayısı</dt><dd className="font-medium">{m.metrics.sheetCount}</dd></div>
          <div><dt className="text-slate-500">Toplam kâğıt</dt><dd className="font-medium">{formatArea(m.metrics.totalSheetAreaMm2)}</dd></div>
          <div><dt className="text-slate-500">Poster alanı</dt><dd className="font-medium">{formatArea(m.metrics.placedPieceAreaMm2)}</dd></div>
          <div><dt className="text-slate-500">Tahmini fire</dt><dd className="font-medium">{formatPercent(m.metrics.wasteRatio)}</dd></div>
          <div><dt className="text-slate-500">Yerleştirilen</dt><dd className="font-medium">{m.metrics.placedPieceCount} parça</dd></div>
          <div><dt className="text-slate-500">Yerleştirilemeyen</dt><dd className="font-medium">{m.metrics.unplacedPieceCount} parça</dd></div>
        </dl>
      </header>

      {m.unplaced.length > 0 && (
        <section className="break-inside-avoid">
          <h2 className="text-base font-semibold">Yerleştirilemeyen siparişler</h2>
          <ul className="mt-1 list-disc pl-5 text-sm">
            {m.unplaced.map((u) => (
              <li key={u.orderNumber}>
                <strong>{u.orderNumber}</strong> ({u.pieceCount} parça): {u.reason}
              </li>
            ))}
          </ul>
        </section>
      )}

      {m.sheets.map((sheet) => (
        <section key={sheet.index} className="break-before-page space-y-3 first-of-type:break-before-auto">
          <h2 className="text-lg font-semibold">
            Tabaka {sheet.index} / {m.sheets.length}{" "}
            <span className="text-sm font-normal text-slate-600">
              · {sheet.placements.length} poster · doluluk {formatPercent(sheet.placedAreaMm2 / (sheet.widthMm * sheet.heightMm))}
            </span>
          </h2>
          <SheetPreview sheet={sheet} marginMm={s.marginMm} className="mx-auto max-h-[150mm] border border-slate-200" />
          <table className="w-full text-xs">
            <thead className="border-b border-slate-300 text-left">
              <tr>
                <th className="py-1 pr-2">Sipariş</th>
                <th className="py-1 pr-2">Parça</th>
                <th className="py-1 pr-2 text-right">Genişlik × yükseklik (mm)</th>
                <th className="py-1 pr-2 text-right">X (mm)</th>
                <th className="py-1 pr-2 text-right">Y (mm)</th>
                <th className="py-1">Yön</th>
              </tr>
            </thead>
            <tbody>
              {sheet.placements.map((p) => (
                <tr key={p.pieceId} className="border-b border-slate-100">
                  <td className="py-0.5 pr-2 font-medium">{p.orderNumber}</td>
                  <td className="py-0.5 pr-2">{p.pieceId}</td>
                  <td className="py-0.5 pr-2 text-right tabular-nums">{formatMm(p.widthMm)} × {formatMm(p.heightMm)}</td>
                  <td className="py-0.5 pr-2 text-right tabular-nums">{formatMm(p.xMm)}</td>
                  <td className="py-0.5 pr-2 text-right tabular-nums">{formatMm(p.yMm)}</td>
                  <td className="py-0.5">{p.rotated ? "90° döndürüldü" : "Normal"}</td>
                </tr>
              ))}
            </tbody>
          </table>
          <p className="text-xs text-slate-500">X/Y: posterin sol üst köşesinin tabakanın sol üst köşesine uzaklığı.</p>
        </section>
      ))}
    </article>
  );
}
