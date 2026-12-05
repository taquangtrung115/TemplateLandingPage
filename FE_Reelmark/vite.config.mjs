import { defineConfig } from "vite";
import react from "@vitejs/plugin-react";

export default defineConfig({
  plugins: [react()],
  server: {
    proxy: {
      "^/t/[^/]+/api/": process.env.ONEPORTAL_API_PROXY_TARGET || "http://127.0.0.1:54612",
      "/api": process.env.ONEPORTAL_API_PROXY_TARGET || "http://127.0.0.1:54612",
      "/quoting": process.env.ONEPORTAL_API_PROXY_TARGET || "http://127.0.0.1:54612",
    },
  },
  test: {
    environment: "jsdom",
    globals: true,
    setupFiles: ["./tests/setup.js"],
    include: ["tests/**/*.test.{js,jsx}"],
    coverage: {
      provider: "v8",
      include: ["src/**/*.{js,jsx}"],
      exclude: ["src/main.jsx"],
      reporter: ["text", "json-summary", "html"],
    },
  },
});
