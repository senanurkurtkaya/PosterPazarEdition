import type { NextConfig } from "next";

// Tarayıcı /api isteklerini Next.js üzerinden ASP.NET Core API'ye iletir; böylece CORS ayarı gerekmez.
const backendUrl = process.env.BACKEND_URL ?? "http://localhost:5080";

const nextConfig: NextConfig = {
  cacheComponents: true,
  partialPrefetching: true,
  turbopack: {
    rules: {
      "*.css": {
        loaders: ["@tailwindcss/turbopack"],
        as: "*.css",
      },
    },
  },
  async rewrites() {
    return [{ source: "/api/:path*", destination: `${backendUrl}/api/:path*` }];
  },
};

export default nextConfig;
