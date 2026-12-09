import type { Metadata } from "next";
import { Suspense } from "react";
import { SavedPlanView } from "@/components/SavedPlanView";
import { Spinner } from "@/components/ui";

export const metadata: Metadata = { title: "Plan Sonucu" };

export default function SavedPlanPage({ params }: PageProps<"/planlar/[id]">) {
  return (
    <Suspense fallback={<Spinner label="Plan yükleniyor…" />}>
      <SavedPlanView params={params} />
    </Suspense>
  );
}
