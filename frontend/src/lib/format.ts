const number = (digits: number) =>
  new Intl.NumberFormat("tr-TR", { maximumFractionDigits: digits, minimumFractionDigits: 0 });

export const formatMm = (value: number) => number(2).format(value);

export const formatSize = (w: number, h: number) => `${formatMm(w)} × ${formatMm(h)} mm`;

/** mm² değerini m² olarak gösterir. */
export const formatArea = (mm2: number) =>
  `${new Intl.NumberFormat("tr-TR", { minimumFractionDigits: 2, maximumFractionDigits: 2 }).format(mm2 / 1_000_000)} m²`;

export const formatPercent = (ratio: number | null) =>
  ratio === null
    ? "Hesaplanamadı"
    : new Intl.NumberFormat("tr-TR", { style: "percent", minimumFractionDigits: 1, maximumFractionDigits: 1 }).format(
        ratio,
      );

export const formatDate = (iso: string) =>
  new Intl.DateTimeFormat("tr-TR", { dateStyle: "medium", timeStyle: "short" }).format(new Date(iso));

/** Sipariş numarasından deterministik, açık tonlu bir renk üretir. */
export function orderColor(orderNumber: string): { fill: string; stroke: string } {
  let hash = 0;
  for (let i = 0; i < orderNumber.length; i++) hash = (hash * 31 + orderNumber.charCodeAt(i)) >>> 0;
  const hue = (hash * 137) % 360;
  return { fill: `hsl(${hue} 70% 88%)`, stroke: `hsl(${hue} 45% 38%)` };
}
