"use client";

import Link from "next/link";
import { useState, type ReactNode } from "react";
import { ComparisonTable, SavingsSummary } from "@/components/ComparisonTable";
import { MethodToggle } from "@/components/MethodToggle";
import { SheetPreview } from "@/components/SheetPreview";
import { UnplacedList } from "@/components/UnplacedList";
import { Card, buttonClass } from "@/components/ui";
import { formatPercent, formatSize } from "@/lib/format";
import { methodOf, type MethodKey, type PlanCalculation } from "@/lib/types";

interface Props {
  result: PlanCalculation;
  heading: string;
  subheading?: ReactNode;
  printHref: (method: MethodKey) => string;
  aside?: ReactNode;
  headerActions?: ReactNode;
}

export function PlanResultView({ result, heading, subheading, printHref, aside, headerActions }: Props) {
  const [method, setMethod] = useState<MethodKey>("onerilen");
  const current = methodOf(result, method);
  const s = result.settings;

  return (
    <div className="space-y-6">
      <div className="flex flex-wrap items-end justify-between gap-4">
        <div>
          <h1 className="text-2xl font-bold text-slate-900">{heading}</h1>
          {subheading && <div className="mt-1 text-sm text-slate-600">{subheading}</div>}
          <p className="mt-1 text-sm text-slate-600">
            Tabaka {formatSize(s.sheetWidthMm, s.sheetHeightMm)} · kenar payı {s.marginMm} mm · kesim boşluğu {s.gapMm} mm ·
            kullanılabilir alan {formatSize(result.usableWidthMm, result.usableHeightMm)} · {result.orderCount} sipariş,{" "}
            {result.pieceCount} parça
          </p>
        </div>
        <div className="flex flex-wrap gap-2">
          {headerActions}
          <Link href={printHref(method)} target="_blank" className={buttonClass.secondary}>
            Yazdırılabilir görünüm
          </Link>
        </div>
      </div>

      <div className="grid gap-6 lg:grid-cols-[minmax(0,1fr)_400px]">
        <section aria-labelledby="yerlesim-baslik" className="min-w-0 space-y-4">
          <div className="flex flex-wrap items-center justify-between gap-3">
            <div>
              <h2 id="yerlesim-baslik" className="text-lg font-semibold text-slate-900">
                Yerleşim önizlemesi · {current.title}
              </h2>
              <p className="text-sm text-slate-600">
                {current.description} {current.metrics.sheetCount} tabaka, fire {formatPercent(current.metrics.wasteRatio)}.
              </p>
            </div>
            <MethodToggle value={method} onChange={setMethod} />
          </div>

          {current.sheets.length === 0 ? (
            <div className="rounded-xl border border-dashed border-slate-300 bg-white p-10 text-center text-sm text-slate-600">
              Hiç tabaka oluşturulmadı: siparişlerin hiçbiri kullanılabilir alana sığmıyor. Sağdaki listeden nedenleri
              inceleyin.
            </div>
          ) : (
            <ol className="grid gap-4 sm:grid-cols-2">
              {current.sheets.map((sheet) => (
                <li key={`${method}-${sheet.index}`} className="rounded-xl border border-slate-200 bg-white p-3 shadow-sm">
                  <div className="mb-2 flex items-baseline justify-between text-sm">
                    <span className="font-semibold text-slate-900">
                      Tabaka {sheet.index} / {current.sheets.length}
                    </span>
                    <span className="text-slate-500">
                      {sheet.placements.length} poster · doluluk{" "}
                      {formatPercent(sheet.placedAreaMm2 / (sheet.widthMm * sheet.heightMm))}
                    </span>
                  </div>
                  <SheetPreview sheet={sheet} marginMm={s.marginMm} />
                </li>
              ))}
            </ol>
          )}
          <p className="text-xs text-slate-500">
            Kesikli çizgi kenar payı sınırıdır. ↻ işareti parçanın 90° döndürüldüğünü gösterir. Parçanın üzerine gelerek
            konumunu görebilirsiniz.
          </p>
        </section>

        <div className="space-y-6">
          <Card title="Yöntem karşılaştırması">
            <div className="space-y-4">
              <SavingsSummary result={result} />
              <ComparisonTable result={result} selected={method} />
              <p className="text-xs text-slate-500">
                İki yöntem aynı yerleştirme algoritmasını, aynı tabaka ölçülerini ve aynı kuralları kullanır; yalnızca
                parçaların işlenme sırası farklıdır. Karşılaştırma: CSV sırası. Önerilen: alana göre büyükten küçüğe
                (eşitlikte CSV sırası).
              </p>
            </div>
          </Card>
          <Card title="Yerleştirilemeyen parçalar">
            <UnplacedList items={current.unplaced} />
          </Card>
          {aside}
        </div>
      </div>
    </div>
  );
}
