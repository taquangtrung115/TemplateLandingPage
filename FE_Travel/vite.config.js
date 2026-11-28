import { defineConfig } from 'vite';
import react from '@vitejs/plugin-react';

const api = { target: process.env.ONEPORTAL_API_PROXY_TARGET || 'http://127.0.0.1:54612', changeOrigin: true };

export default defineConfig({
  plugins: [react()],
  server: { port: 5179, strictPort: true, proxy: { '^/t/[^/]+/api/': api, '/api': api } },
  preview: { port: 5179, proxy: { '^/t/[^/]+/api/': api, '/api': api } },
});
