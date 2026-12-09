"use client";

import { useRouter } from "next/navigation";
import { use, useEffect, useMemo, useState, type ChangeEvent } from "react";
import { browser } from "react-dom";
import { Alert, Card, Spinner, buttonClass } from "@/components/ui";
import { ApiError, api } from "@/lib/api";
import { DEFAULT_SETTINGS, readDraft, writeDraft } from "@/lib/draft";
import { formatMm, formatSize } from "@/lib/format";
import type { FieldError, ParseResponse, PlanSettings, SampleInfo } from "@/lib/types";

type SettingKey = keyof PlanSettings;
type SettingInputs = Record<SettingKey, string>;

const fields: { key: SettingKey; label: string; help: string }[] = [
  { key: "sheetWidthMm", label: "Tabaka genişliği", help: "Kâğıdın yatay ölçüsü" },
  { key: "sheetHeightMm", label: "Tabaka yüksekliği", help: "Kâğıdın dikey ölçüsü" },
  { key: "marginMm", label: "Kenar payı", help: "Dört kenarda boş kalır" },
  { key: "gapMm", label: "Minimum kesim boşluğu", help: "Posterler arasında" },
];

const presets: { label: string; w: number; h: number }[] = [
  { label: "700 × 1000", w: 700, h: 1000 },
  { label: "500 × 700", w: 500, h: 700 },
  { label: "1000 × 1400", w: 1000, h: 1400 },
  { label: "SRA3 320 × 450", w: 320, h: 450 },
];

const MAX_FILE_BYTES = 1024 * 1024;

const toInputs = (s: PlanSettings): SettingInputs => ({
  sheetWidthMm: String(s.sheetWidthMm),
  sheetHeightMm: String(s.sheetHeightMm),
  marginMm: String(s.marginMm),
  gapMm: String(s.gapMm),
});

function parseSettings(inputs: SettingInputs): { settings: PlanSettings | null; errors: FieldError[] } {
  const errors: FieldError[] = [];
  const values = {} as PlanSettings;
  for (const f of fields) {
    const raw = inputs[f.key].trim().replace(",", ".");
    const n = Number(raw);
    if (raw === "" || !Number.isFinite(n)) {
      errors.push({ field: f.key, message: `${f.label} için bir sayı girin.` });
    } else {
      values[f.key] = n;
    }
  }
  return { settings: errors.length ? null : values, errors };
}

const normalizeField = (field: string) => field.charAt(0).toLowerCase() + field.slice(1);

export function NewPlanForm() {
  // Taslak sessionStorage'da durduğu için bu bileşen yalnızca tarayıcıda çizilir.
  use(browser("Taslak plan sessionStorage'dan okunuyor."));
  const router = useRouter();
  const [initial] = useState(() => readDraft());

  const [csvContent, setCsvContent] = useState(initial?.csvContent ?? "");
  const [sourceName, setSourceName] = useState(initial?.sourceName ?? "");
  const [parse, setParse] = useState<ParseResponse | null>(initial?.parse ?? null);
  const [parsing, setParsing] = useState(false);
  const [loadError, setLoadError] = useState<string | null>(null);
  const [inputs, setInputs] = useState<SettingInputs>(toInputs(initial?.settings ?? DEFAULT_SETTINGS));
  const [serverSettingErrors, setServerSettingErrors] = useState<FieldError[]>([]);
  const [calculating, setCalculating] = useState(false);
  const [calcError, setCalcError] = useState<string | null>(null);
  const [samples, setSamples] = useState<SampleInfo[] | null>(null);
  const [samplesError, setSamplesError] = useState<string | null>(null);
  const [editorText, setEditorText] = useState(initial?.csvContent ?? "");

  useEffect(() => {
    api
      .samples()
      .then(setSamples)
      .catch((e: unknown) => setSamplesError(e instanceof Error ? e.message : "Örnekler yüklenemedi."));
  }, []);

  const { settings, errors: localSettingErrors } = useMemo(() => parseSettings(inputs), [inputs]);
  const settingErrors = localSettingErrors.length ? localSettingErrors : serverSettingErrors;
  const usable = settings
    ? { w: settings.sheetWidthMm - 2 * settings.marginMm, h: settings.sheetHeightMm - 2 * settings.marginMm }
    : null;

  const persist = (patch: Partial<Parameters<typeof writeDraft>[0]>) => {
    const current = readDraft();
    writeDraft({
      csvContent,
      sourceName,
      settings: settings ?? DEFAULT_SETTINGS,
      parse,
      computed: current?.computed ?? null,
      ...patch,
    });
  };

  async function validateCsv(content: string, name: string) {
    setCsvContent(content);
    setEditorText(content);
    setSourceName(name);
    setParsing(true);
    setLoadError(null);
    setCalcError(null);
    try {
      const result = await api.parse(content);
      setParse(result);
      persist({ csvContent: content, sourceName: name, parse: result });
    } catch (e) {
      setParse(null);
      setLoadError(e instanceof Error ? e.message : "CSV doğrulanamadı.");
    } finally {
      setParsing(false);
    }
  }

  async function loadSample(sample: SampleInfo) {
    setParsing(true);
    setLoadError(null);
    try {
      const text = await api.sampleCsv(sample.id);
      await validateCsv(text, sample.fileName);
    } catch (e) {
      setParsing(false);
      setLoadError(e instanceof Error ? e.message : "Örnek yüklenemedi.");
    }
  }

  async function onFile(e: ChangeEvent<HTMLInputElement>) {
    const file = e.target.files?.[0];
    e.target.value = "";
    if (!file) return;
    if (!file.name.toLowerCase().endsWith(".csv")) {
      setLoadError(`"${file.name}" bir CSV dosyası değil. Lütfen .csv uzantılı bir dosya seçin.`);
      return;
    }
    if (file.size > MAX_FILE_BYTES) {
      setLoadError("Dosya 1 MB'tan büyük. Lütfen siparişleri daha küçük dosyalara bölün.");
      return;
    }
    await validateCsv(await file.text(), file.name);
  }

  function updateInput(key: SettingKey, value: string) {
    const next = { ...inputs, [key]: value };
    setInputs(next);
    setServerSettingErrors([]);
    const parsed = parseSettings(next).settings;
    if (parsed) persist({ settings: parsed });
  }

  function applyPreset(w: number, h: number) {
    const next = { ...inputs, sheetWidthMm: String(w), sheetHeightMm: String(h) };
    setInputs(next);
    setServerSettingErrors([]);
    const parsed = parseSettings(next).settings;
    if (parsed) persist({ settings: parsed });
  }

  const csvErrorRows = new Set(parse?.errors.map((e) => e.rowNumber ?? 0));
  const csvReady = !!parse && parse.isValid && !parsing;
  const blockers: string[] = [];
  if (!parse) blockers.push("Önce bir CSV yükleyin veya örnek siparişleri açın.");
  else if (!parse.isValid) blockers.push("CSV'deki hatalı satırları düzeltin.");
  if (localSettingErrors.length) blockers.push("Tabaka ayarlarını tamamlayın.");
  if (usable && (usable.w <= 0 || usable.h <= 0)) blockers.push("Kenar payı tabakaya göre çok büyük.");

  async function calculate() {
    if (!settings || !csvReady) return;
    setCalculating(true);
    setCalcError(null);
    setServerSettingErrors([]);
    try {
      const result = await api.calculate(csvContent, settings);
      writeDraft({
        csvContent,
        sourceName,
        settings,
        parse,
        computed: { csvContent, sourceName, settings, result },
      });
      router.push("/sonuc");
    } catch (e) {
      if (e instanceof ApiError && e.validation) {
        setServerSettingErrors(e.validation.settingErrors.map((f) => ({ ...f, field: normalizeField(f.field) })));
        if (e.validation.csvErrors.length && parse) {
          setParse({ ...parse, errors: e.validation.csvErrors, isValid: false });
        }
        setCalcError(e.message);
      } else {
        setCalcError(e instanceof Error ? e.message : "Plan oluşturulamadı.");
      }
      setCalculating(false);
    }
  }

  return (
    <div className="space-y-6">
      <div>
        <h1 className="text-2xl font-bold text-slate-900">Yeni Plan</h1>
        <p className="mt-1 max-w-3xl text-sm text-slate-600">
          Siparişleri yükleyin, tabaka ölçülerini girin. Aynı siparişler iki sıralamayla planlanır ve kâğıt kullanımı
          karşılaştırılır. Tüm ölçüler milimetredir.
        </p>
      </div>

      <Card
        title="1. Siparişler"
        actions={
          <a href="/api/template.csv" download="siparis-sablonu.csv" className="text-sm font-medium text-indigo-700 hover:underline">
            CSV şablonunu indir
          </a>
        }
      >
        <div className="grid gap-4 md:grid-cols-2">
          <div className="rounded-lg border border-dashed border-slate-300 p-4">
            <p className="text-sm font-medium text-slate-900">Kendi CSV dosyanızı yükleyin</p>
            <p className="mt-1 text-xs text-slate-500">
              Sütunlar: <code>orderNumber, widthMm, heightMm, quantity, allowRotation</code>
            </p>
            <label className={`${buttonClass.secondary} mt-3 cursor-pointer`}>
              CSV dosyası seç
              <input type="file" accept=".csv,text/csv" className="sr-only" onChange={onFile} disabled={parsing} />
            </label>
          </div>
          <div className="rounded-lg border border-slate-200 bg-slate-50 p-4">
            <p className="text-sm font-medium text-slate-900">Sentetik örnek siparişler</p>
            <p className="mt-1 text-xs text-slate-500">Demo amaçlı uydurma verilerdir; gerçek işletme verisi değildir.</p>
            <div className="mt-3 space-y-3">
              {samples === null && !samplesError && <Spinner label="Örnekler yükleniyor…" />}
              {samplesError && <p className="text-sm text-red-700">{samplesError}</p>}
              {samples?.map((s) => (
                <div key={s.id} className="flex flex-col gap-1 sm:flex-row sm:items-start sm:gap-3">
                  <button
                    type="button"
                    className={`${buttonClass.secondary} shrink-0`}
                    onClick={() => loadSample(s)}
                    disabled={parsing}
                    aria-describedby={`ornek-${s.id}`}
                  >
                    {s.title}
                  </button>
                  <p id={`ornek-${s.id}`} className="text-xs text-slate-500">
                    {s.description}
                  </p>
                </div>
              ))}
            </div>
          </div>
        </div>

        <div className="mt-4 space-y-3">
          {parsing && <Spinner label="CSV doğrulanıyor…" />}
          {loadError && <Alert tone="error" title="Dosya yüklenemedi">{loadError}</Alert>}
          {!parse && !parsing && !loadError && (
            <p className="text-sm text-slate-500">Henüz sipariş yüklenmedi.</p>
          )}

          {parse && !parsing && (
            <>
              {parse.isValid ? (
                <Alert tone="success" title={`${sourceName || "CSV"} geçerli`}>
                  {parse.orders.length} sipariş, toplam {parse.totalPieces} parça okundu.
                </Alert>
              ) : (
                <Alert tone="error" title={`${sourceName || "CSV"} içinde hatalar var — plan oluşturulamaz`}>
                  <p>
                    {csvErrorRows.size} satırda sorun bulundu. Aşağıdaki hataları düzeltip dosyayı yeniden yükleyin veya
                    CSV içeriğini bu sayfada düzenleyin.
                  </p>
                  <ul className="mt-2 max-h-56 list-disc space-y-1 overflow-auto pl-5">
                    {parse.errors.map((err, i) => (
                      <li key={i}>
                        <span className="font-semibold">{err.rowNumber ? `Satır ${err.rowNumber}` : "Dosya"}</span>
                        {err.column && <span className="text-red-700"> ({err.column})</span>}: {err.message}
                      </li>
                    ))}
                  </ul>
                </Alert>
              )}

              {parse.orders.length > 0 && (
                <div className="max-h-72 overflow-auto rounded-lg border border-slate-200">
                  <table className="w-full text-sm">
                    <thead className="sticky top-0 bg-slate-50 text-left text-xs uppercase tracking-wide text-slate-500">
                      <tr>
                        <th className="px-3 py-2 font-medium">Satır</th>
                        <th className="px-3 py-2 font-medium">Sipariş</th>
                        <th className="px-3 py-2 text-right font-medium">Ölçü (mm)</th>
                        <th className="px-3 py-2 text-right font-medium">Adet</th>
                        <th className="px-3 py-2 font-medium">Döndürme</th>
                      </tr>
                    </thead>
                    <tbody>
                      {parse.orders.map((o) => (
                        <tr key={o.rowNumber} className="border-t border-slate-100">
                          <td className="px-3 py-1.5 text-slate-500">{o.rowNumber}</td>
                          <td className="px-3 py-1.5 font-medium text-slate-900">{o.orderNumber}</td>
                          <td className="px-3 py-1.5 text-right tabular-nums">
                            {formatMm(o.widthMm)} × {formatMm(o.heightMm)}
                          </td>
                          <td className="px-3 py-1.5 text-right tabular-nums">{o.quantity}</td>
                          <td className="px-3 py-1.5">{o.allowRotation ? "İzinli" : "Kapalı"}</td>
                        </tr>
                      ))}
                    </tbody>
                  </table>
                </div>
              )}
            </>
          )}

          {csvContent && (
            <details className="rounded-lg border border-slate-200 p-3" open={!!parse && !parse.isValid}>
              <summary className="cursor-pointer text-sm font-medium text-slate-700">CSV içeriğini görüntüle / düzenle</summary>
              <textarea
                aria-label="CSV içeriği"
                className="mt-3 h-48 w-full rounded-md border border-slate-300 p-2 font-mono text-xs"
                value={editorText}
                onChange={(e) => setEditorText(e.target.value)}
                spellCheck={false}
              />
              <button
                type="button"
                className={`${buttonClass.secondary} mt-2`}
                disabled={parsing || editorText === csvContent}
                onClick={() => validateCsv(editorText, sourceName || "düzenlenmiş.csv")}
              >
                Değişiklikleri doğrula
              </button>
            </details>
          )}
        </div>
      </Card>

      <Card title="2. Tabaka ve kesim ayarları">
        <p className="mb-3 text-sm text-slate-600">Bir planlamada tek kâğıt boyutu ve tek malzeme kullanılır.</p>
        <div className="mb-4 flex flex-wrap items-center gap-2">
          <span className="text-xs text-slate-500">Hazır ölçüler:</span>
          {presets.map((p) => (
            <button
              key={p.label}
              type="button"
              className="rounded-full border border-slate-300 px-3 py-1 text-xs text-slate-700 hover:bg-slate-50"
              onClick={() => applyPreset(p.w, p.h)}
            >
              {p.label}
            </button>
          ))}
        </div>
        <div className="grid gap-4 sm:grid-cols-2 lg:grid-cols-4">
          {fields.map((f) => {
            const err = settingErrors.find((e) => e.field === f.key);
            return (
              <label key={f.key} className="block text-sm">
                <span className="font-medium text-slate-800">{f.label} (mm)</span>
                <input
                  type="number"
                  inputMode="decimal"
                  min={0}
                  step="0.1"
                  value={inputs[f.key]}
                  onChange={(e) => updateInput(f.key, e.target.value)}
                  aria-invalid={!!err}
                  className={`mt-1 w-full rounded-md border px-3 py-2 tabular-nums ${err ? "border-red-400 bg-red-50" : "border-slate-300"}`}
                />
                <span className={`mt-1 block text-xs ${err ? "text-red-700" : "text-slate-500"}`}>{err ? err.message : f.help}</span>
              </label>
            );
          })}
        </div>
        {usable && (
          <p className={`mt-3 text-sm ${usable.w > 0 && usable.h > 0 ? "text-slate-600" : "font-medium text-red-700"}`}>
            {usable.w > 0 && usable.h > 0
              ? `Kullanılabilir alan: ${formatSize(usable.w, usable.h)}`
              : "Kenar payı çok büyük: dört kenardan pay düşüldüğünde kullanılabilir alan kalmıyor."}
          </p>
        )}
      </Card>

      <div className="flex flex-col gap-3 rounded-xl border border-slate-200 bg-white p-5 shadow-sm sm:flex-row sm:items-center sm:justify-between">
        <div className="text-sm text-slate-600">
          {blockers.length ? (
            <ul className="list-disc pl-5">{blockers.map((b) => <li key={b}>{b}</li>)}</ul>
          ) : (
            <p>Hazır. Karşılaştırma ve önerilen yöntem birlikte hesaplanacak.</p>
          )}
        </div>
        <button type="button" className={buttonClass.primary} disabled={blockers.length > 0 || calculating} onClick={calculate}>
          {calculating ? "Planlanıyor…" : "Planı oluştur"}
        </button>
      </div>
      {calcError && <Alert tone="error" title="Plan oluşturulamadı">{calcError}</Alert>}
    </div>
  );
}
