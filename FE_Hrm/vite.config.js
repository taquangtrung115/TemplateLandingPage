import { defineConfig } from 'vite';
import react from '@vitejs/plugin-react';

const gateway = { target: process.env.ONEPORTAL_API_PROXY_TARGET || 'http://127.0.0.1:54612', changeOrigin: true };
const proxy = { '^/t/[^/]+/api/': gateway, '/api': gateway };

export default defineConfig({
  plugins: [react()],
  server: { port: 5181, strictPort: true, proxy },
  preview: { port: 5181, strictPort: true, proxy },
  test: { environment: 'jsdom', restoreMocks: true },
});
