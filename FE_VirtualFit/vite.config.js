import { defineConfig } from 'vite';
import react from '@vitejs/plugin-react';

const proxy = { target: process.env.ONEPORTAL_API_PROXY_TARGET || 'http://127.0.0.1:54612', changeOrigin: true };
const server = { port: 5178, strictPort: true, proxy: { '^/t/[^/]+/api/': proxy, '/api': proxy } };

export default defineConfig({
  plugins: [react()],
  resolve: { dedupe: ['react', 'react-dom'] },
  server,
  preview: server,
  test: { environment: 'jsdom', setupFiles: ['./test/setup.js'] },
});

