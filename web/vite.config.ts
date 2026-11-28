import { defineConfig } from "vite";
import react from "@vitejs/plugin-react";

const backend = "http://localhost:5035";

// Paths the ASP.NET host owns. changeOrigin stays off so the backend sees
// Host: localhost:5173 and builds OIDC redirect URIs for the dev server.
const backendPaths = ["/api", "/auth", "/signin-oidc", "/signout-callback-oidc"];

export default defineConfig({
  plugins: [react()],
  build: {
    outDir: "../provisionerApi/wwwroot",
    emptyOutDir: true,
  },
  server: {
    port: 5173,
    strictPort: true,
    proxy: Object.fromEntries(
      backendPaths.map((path) => [path, { target: backend, changeOrigin: false }]),
    ),
  },
});
