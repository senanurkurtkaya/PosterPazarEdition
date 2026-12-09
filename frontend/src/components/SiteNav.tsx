"use client";

import Link from "next/link";
import { usePathname } from "next/navigation";

const links = [
  { href: "/", label: "Yeni Plan" },
  { href: "/sonuc", label: "Plan Sonucu" },
  { href: "/planlar", label: "Kayıtlı Planlar" },
];

function activeHrefFor(pathname: string): string | null {
  if (pathname === "/") return "/";
  if (pathname.startsWith("/sonuc")) return "/sonuc";
  if (pathname.startsWith("/planlar")) return "/planlar";
  return null;
}

export function SiteNav() {
  return <NavList activeHref={activeHrefFor(usePathname())} />;
}

export function NavList({ activeHref }: { activeHref: string | null }) {
  return (
    <nav aria-label="Ana menü">
      <ul className="flex flex-wrap gap-1">
        {links.map((l) => {
          const active = l.href === activeHref;
          return (
            <li key={l.href}>
              <Link
                href={l.href}
                aria-current={active ? "page" : undefined}
                className={`rounded-md px-3 py-1.5 text-sm font-medium ${
                  active ? "bg-indigo-50 text-indigo-700" : "text-slate-600 hover:bg-slate-100 hover:text-slate-900"
                }`}
              >
                {l.label}
              </Link>
            </li>
          );
        })}
      </ul>
    </nav>
  );
}
