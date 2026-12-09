import { Suspense } from "react";
import { NewPlanForm } from "@/components/NewPlanForm";
import { Spinner } from "@/components/ui";

export default function NewPlanPage() {
  return (
    <Suspense fallback={<Spinner label="Yükleniyor…" />}>
      <NewPlanForm />
    </Suspense>
  );
}
