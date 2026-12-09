import type { UnplacedOrder } from "@/lib/types";

export function UnplacedList({ items }: { items: UnplacedOrder[] }) {
  if (items.length === 0) {
    return <p className="text-sm text-slate-600">Tüm parçalar yerleştirildi.</p>;
  }
  const total = items.reduce((s, i) => s + i.pieceCount, 0);
  return (
    <div>
      <p className="mb-3 text-sm text-slate-700">
        {total} parça kullanılabilir alana sığmadığı için planın dışında bırakıldı. Diğer parçalar normal şekilde planlandı.
      </p>
      <ul className="space-y-2">
        {items.map((u) => (
          <li key={u.orderNumber} className="rounded-lg border border-red-200 bg-red-50 px-3 py-2 text-sm">
            <p className="font-semibold text-red-900">
              {u.orderNumber} <span className="font-normal text-red-700">· {u.pieceCount} parça</span>
            </p>
            <p className="text-red-800">{u.reason}</p>
          </li>
        ))}
      </ul>
    </div>
  );
}
