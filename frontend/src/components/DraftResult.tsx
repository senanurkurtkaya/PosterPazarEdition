"use client";

import Link from "next/link";
import { useRouter } from "next/navigation";
import { use, useState, type FormEvent } from "react";
import { browser } from "react-dom";
import { PlanResultView } from "@/components/PlanResultView";
import { Alert, Card, buttonClass } from "@/components/ui";
import { ApiError, api } from "@/lib/api";
import { readDraft, type ComputedPlan } from "@/lib/draft";

export function DraftResult() {
  use(browser("Kaydedilmemiş plan sessionStorage'dan okunuyor."));
  const [computed] = useState(() => readDraft()?.computed ?? null);

  if (!computed) {
    return (
      <div className="mx-auto max-w-xl rounded-xl border border-dashed border-slate-300 bg-white p-10 text-center">
        <h1 className="text-xl font-semibold text-slate-900">Henüz oluşturulmuş bir plan yok</h1>
        <p className="mt-2 text-sm text-slate-600">
          Sonuçları görmek için Yeni Plan ekranında siparişleri yükleyip “Planı oluştur” düğmesine basın ya da kayıtlı bir
          planı açın.
        </p>
        <div className="mt-5 flex justify-center gap-2">
          <Link href="/" className={buttonClass.primary}>
            Yeni Plan
          </Link>
          <Link href="/planlar" className={buttonClass.secondary}>
            Kayıtlı Planlar
          </Link>
        </div>
      </div>
    );
  }

  return (
    <PlanResultView
      result={computed.result}
      heading="Plan Sonucu"
      subheading={
        <span>
          Kaynak: <strong>{computed.sourceName || "CSV"}</strong> ·{" "}
          <span className="text-amber-700">Henüz kaydedilmedi</span>
        </span>
      }
      printHref={(m) => `/yazdir?kaynak=taslak&yontem=${m}`}
      headerActions={
        <Link href="/" className={buttonClass.secondary}>
          Girdileri düzenle
        </Link>
      }
      aside={<SavePlanForm computed={computed} />}
    />
  );
}

function defaultName(computed: ComputedPlan) {
  const base = computed.sourceName.replace(/\.csv$/i, "") || "Plan";
  const date = new Intl.DateTimeFormat("tr-TR", { dateStyle: "short" }).format(new Date());
  return `${base} – ${date}`;
}

function SavePlanForm({ computed }: { computed: ComputedPlan }) {
  const router = useRouter();
  const [name, setName] = useState(() => defaultName(computed));
  const [saving, setSaving] = useState(false);
  const [error, setError] = useState<string | null>(null);

  async function onSubmit(e: FormEvent) {
    e.preventDefault();
    if (!name.trim()) {
      setError("Plan adı boş olamaz.");
      return;
    }
    setSaving(true);
    setError(null);
    try {
      const saved = await api.save(name.trim(), computed.csvContent, computed.settings);
      router.push(`/planlar/${saved.id}`);
    } catch (err) {
      const details =
        err instanceof ApiError && err.validation
          ? [...err.validation.settingErrors, ...err.validation.csvErrors].map((x) => x.message).join(" ")
          : null;
      setError(details || (err instanceof Error ? err.message : "Plan kaydedilemedi."));
      setSaving(false);
    }
  }

  return (
    <Card title="Planı kaydet">
      <form onSubmit={onSubmit} className="space-y-3">
        <label className="block text-sm">
          <span className="font-medium text-slate-800">Plan adı</span>
          <input
            value={name}
            onChange={(e) => setName(e.target.value)}
            maxLength={120}
            className="mt-1 w-full rounded-md border border-slate-300 px-3 py-2"
          />
        </label>
        <p className="text-xs text-slate-500">Giriş ayarları, siparişler ve iki yöntemin sonuçları birlikte saklanır.</p>
        {error && <Alert tone="error">{error}</Alert>}
        <button type="submit" className={buttonClass.primary} disabled={saving}>
          {saving ? "Kaydediliyor…" : "Kaydet"}
        </button>
      </form>
    </Card>
  );
}
