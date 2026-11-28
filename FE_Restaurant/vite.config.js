import { defineConfig } from 'vite';
import react from '@vitejs/plugin-react';

const api = { target: process.env.ONEPORTAL_API_PROXY_TARGET || 'http://127.0.0.1:54612', changeOrigin: true };
const proxy = { '^/t/[^/]+/api/': api, '/api': api };

export default defineConfig({
  plugins: [react()],
  server: { port: 5180, strictPort: true, proxy },
  preview: { port: 5180, strictPort: true, proxy },
});
