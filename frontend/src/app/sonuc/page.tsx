import type { Metadata } from "next";
import { Suspense } from "react";
import { DraftResult } from "@/components/DraftResult";
import { Spinner } from "@/components/ui";

export const metadata: Metadata = { title: "Plan Sonucu" };

export default function ResultPage() {
  return (
    <Suspense fallback={<Spinner label="Plan yükleniyor…" />}>
      <DraftResult />
    </Suspense>
  );
}
