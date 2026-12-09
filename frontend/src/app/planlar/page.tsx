import type { Metadata } from "next";
import { SavedPlansList } from "@/components/SavedPlansList";

export const metadata: Metadata = { title: "Kayıtlı Planlar" };

export default function SavedPlansPage() {
  return <SavedPlansList />;
}
