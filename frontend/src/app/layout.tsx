import type { Metadata } from "next";
import Link from "next/link";
import { Suspense } from "react";
import { Geist } from "next/font/google";
import { NavList, SiteNav } from "@/components/SiteNav";
import "./globals.css";

const geistSans = Geist({ variable: "--font-geist-sans", subsets: ["latin", "latin-ext"] });

export const metadata: Metadata = {
  title: { default: "Baskı Planlayıcısı", template: "%s · Baskı Planlayıcısı" },
  description: "Dikdörtgen baskı işlerini kâğıt tabakalarına yerleştirin ve malzeme kullanımını karşılaştırın.",
};

export default function RootLayout({ children }: LayoutProps<"/">) {
  return (
    <html lang="tr" className={`${geistSans.variable} h-full antialiased`}>
      <body className="flex min-h-full flex-col bg-slate-50 text-slate-900 print:bg-white">
        <header className="border-b border-slate-200 bg-white print:hidden">
          <div className="mx-auto flex max-w-7xl flex-wrap items-center justify-between gap-3 px-4 py-3 sm:px-6">
            <Link href="/" className="flex items-center gap-2 font-semibold text-slate-900">
              <span aria-hidden className="grid h-7 w-7 grid-cols-2 gap-0.5 rounded bg-indigo-600 p-1">
                <span className="rounded-sm bg-white/90" />
                <span className="rounded-sm bg-white/60" />
                <span className="col-span-2 rounded-sm bg-white/75" />
              </span>
              Baskı Planlayıcısı
            </Link>
            <Suspense fallback={<NavList activeHref={null} />}>
              <SiteNav />
            </Suspense>
          </div>
        </header>
        <main className="mx-auto w-full max-w-7xl flex-1 px-4 py-6 sm:px-6 print:max-w-none print:p-0">{children}</main>
        <footer className="border-t border-slate-200 py-4 text-center text-xs text-slate-500 print:hidden">
          Portföy projesi · Demo verileri sentetiktir, gerçek işletme verisi içermez.
        </footer>
      </body>
    </html>
  );
}
