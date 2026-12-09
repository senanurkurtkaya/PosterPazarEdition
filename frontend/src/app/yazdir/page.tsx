import type { Metadata } from "next";
import { Suspense } from "react";
import { PrintView } from "@/components/PrintView";
import { Spinner } from "@/components/ui";

export const metadata: Metadata = { title: "Yazdırılabilir görünüm" };

export default function PrintPage() {
  return (
    <Suspense fallback={<Spinner label="Hazırlanıyor…" />}>
      <PrintView />
    </Suspense>
  );
}
