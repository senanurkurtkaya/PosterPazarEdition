"use client";

import Link from "next/link";
import { useRouter } from "next/navigation";
import { use, useEffect, useState } from "react";
import { PlanResultView } from "@/components/PlanResultView";
import { Alert, Spinner, buttonClass } from "@/components/ui";
import { api } from "@/lib/api";
import { writeDraft } from "@/lib/draft";
import { formatDate } from "@/lib/format";
import type { SavedPlan } from "@/lib/types";

export function SavedPlanView({ params }: { params: Promise<{ id: string }> }) {
  const { id } = use(params);
  const router = useRouter();
  const [plan, setPlan] = useState<SavedPlan | null>(null);
  const [error, setError] = useState<string | null>(null);

  useEffect(() => {
    let cancelled = false;
    api
      .get(id)
      .then((p) => !cancelled && setPlan(p))
      .catch((e: unknown) => !cancelled && setError(e instanceof Error ? e.message : "Plan yüklenemedi."));
    return () => {
      cancelled = true;
    };
  }, [id]);

  if (error) {
    return (
      <div className="mx-auto max-w-xl space-y-4">
        <Alert tone="error" title="Plan açılamadı">
          {error}
        </Alert>
        <Link href="/planlar" className={buttonClass.secondary}>
          Kayıtlı Planlar’a dön
        </Link>
      </div>
    );
  }

  if (!plan) {
    return <Spinner label="Plan yükleniyor…" />;
  }

  function copyToNewPlan(p: SavedPlan) {
    // Kayıtlı girdileri Yeni Plan ekranına taşır; kullanıcı değiştirip yeni bir plan oluşturabilir.
    writeDraft({
      csvContent: p.csvContent,
      sourceName: `${p.name}.csv`,
      settings: p.settings,
      parse: { orders: p.orders, errors: [], totalPieces: p.result.pieceCount, isValid: true },
      computed: null,
    });
    router.push("/");
  }

  return (
    <PlanResultView
      result={plan.result}
      heading={plan.name}
      subheading={<span>Kayıtlı plan · {formatDate(plan.createdAt)}</span>}
      printHref={(m) => `/yazdir?plan=${plan.id}&yontem=${m}`}
      headerActions={
        <button type="button" className={buttonClass.secondary} onClick={() => copyToNewPlan(plan)}>
          Girdileri yeni plana aktar
        </button>
      }
    />
  );
}
