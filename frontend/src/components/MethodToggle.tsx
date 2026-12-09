"use client";

import type { MethodKey } from "@/lib/types";

const options: { key: MethodKey; label: string }[] = [
  { key: "onerilen", label: "Önerilen yöntem" },
  { key: "karsilastirma", label: "Karşılaştırma yöntemi" },
];

export function MethodToggle({ value, onChange }: { value: MethodKey; onChange: (m: MethodKey) => void }) {
  return (
    <div role="group" aria-label="Gösterilen yöntem" className="inline-flex rounded-lg border border-slate-300 bg-slate-100 p-1">
      {options.map((o) => (
        <button
          key={o.key}
          type="button"
          aria-pressed={value === o.key}
          onClick={() => onChange(o.key)}
          className={`rounded-md px-3 py-1.5 text-sm font-medium transition ${
            value === o.key ? "bg-white text-indigo-700 shadow-sm" : "text-slate-600 hover:text-slate-900"
          }`}
        >
          {o.label}
        </button>
      ))}
    </div>
  );
}
