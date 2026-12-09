import { formatMm, orderColor } from "@/lib/format";
import type { Sheet } from "@/lib/types";

interface Props {
  sheet: Sheet;
  marginMm: number;
  className?: string;
}

/**
 * Tabakanın ölçekli SVG önizlemesi. viewBox milimetre cinsindendir, böylece çizim ölçüye sadıktır.
 * Kesikli çizgi kenar payı sınırını gösterir.
 */
export function SheetPreview({ sheet, marginMm, className = "" }: Props) {
  const W = sheet.widthMm;
  const H = sheet.heightMm;
  const maxFont = Math.min(W, H) * 0.045;
  const stroke = Math.max(W, H) / 500;

  return (
    <svg
      viewBox={`0 0 ${W} ${H}`}
      className={`h-auto w-full ${className}`}
      role="img"
      aria-label={`Tabaka ${sheet.index}: ${formatMm(W)} × ${formatMm(H)} mm, ${sheet.placements.length} poster`}
    >
      <rect x={0} y={0} width={W} height={H} fill="#ffffff" stroke="#94a3b8" strokeWidth={stroke * 1.5} />
      {marginMm > 0 && (
        <rect
          x={marginMm}
          y={marginMm}
          width={W - 2 * marginMm}
          height={H - 2 * marginMm}
          fill="none"
          stroke="#cbd5e1"
          strokeWidth={stroke}
          strokeDasharray={`${stroke * 6} ${stroke * 4}`}
        />
      )}
      {sheet.placements.map((p) => {
        const color = orderColor(p.orderNumber);
        const size = `${formatMm(p.widthMm)}×${formatMm(p.heightMm)}${p.rotated ? " ↻" : ""}`;
        const longest = Math.max(p.orderNumber.length, size.length);
        const font = Math.max(Math.min(p.widthMm / (longest * 0.62), p.heightMm / 3.2, maxFont), 1);
        const cx = p.xMm + p.widthMm / 2;
        const cy = p.yMm + p.heightMm / 2;
        return (
          <g key={p.pieceId}>
            <title>
              {`${p.orderNumber} (${p.pieceId}) · ${formatMm(p.widthMm)} × ${formatMm(p.heightMm)} mm · konum ${formatMm(p.xMm)}, ${formatMm(p.yMm)} mm${p.rotated ? " · 90° döndürüldü" : ""}`}
            </title>
            <rect
              x={p.xMm}
              y={p.yMm}
              width={p.widthMm}
              height={p.heightMm}
              fill={color.fill}
              stroke={color.stroke}
              strokeWidth={stroke}
            />
            <text
              x={cx}
              y={cy - font * 0.55}
              fontSize={font}
              textAnchor="middle"
              dominantBaseline="central"
              fill="#0f172a"
              fontWeight={600}
            >
              {p.orderNumber}
            </text>
            <text x={cx} y={cy + font * 0.6} fontSize={font * 0.85} textAnchor="middle" dominantBaseline="central" fill="#334155">
              {size}
            </text>
          </g>
        );
      })}
    </svg>
  );
}
