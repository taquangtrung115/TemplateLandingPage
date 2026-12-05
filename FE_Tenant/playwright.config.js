import { defineConfig, devices } from '@playwright/test';
import { fileURLToPath } from 'node:url';
import path from 'node:path';
const root = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..');
const apps = {
  Tenancy: ['FE_Tenant', 5185, 'TENANT'],
  Landing: ['FE_TemplateLandingPage', 5183, 'LANDING'],
  Quoting: ['FE_Quoting', 5184, 'QUOTING'],
  Portal: ['FE_Portal', 5176],
  PhotoPrint: ['FE_PhotoPrint', 5177, 'PHOTOPRINT'],
  VirtualFit: ['FE_VirtualFit', 5178, 'VIRTUALFIT'],
  Travel: ['FE_Travel', 5179, 'TRAVEL'],
  Restaurant: ['FE_Restaurant', 5180, 'RESTAURANT'],
  Hrm: ['FE_Hrm', 5181, 'HRM'],
};
const gateway = 'http://127.0.0.1:54622';
const selection = process.env.ONEPORTAL_E2E_APP;
if (selection && selection !== 'Gateway' && !Object.hasOwn(apps, selection)) {
  throw new Error(`Unknown app "${selection}". Choose ${[...Object.keys(apps), 'Gateway'].join(', ')}.`);
}
const results = path.join(root, 'PromtAI/.codex/results/multi-tenant-20261114/browser', selection || 'all');
const selectedApps = selection === 'Gateway' ? []
  : selection === 'Portal' ? ['Portal', 'Hrm']
    : selection ? [selection] : Object.keys(apps);
const origins = Object.fromEntries(Object.values(apps).filter(([, , key]) => key)
  .map(([, port, key]) => [`VITE_${key}_ORIGIN`, `http://127.0.0.1:${port}`]));

export default defineConfig({
  testDir: './e2e',
  testMatch: selection === 'Gateway' ? '**/platform/gateway/**/*.spec.js'
    : selection ? `**/apps/${selection}/**/*.spec.js` : '**/*.spec.js',
  workers: 1, fullyParallel: false, timeout: 90000,
  expect: { timeout: 15000 }, outputDir: path.join(results, 'artifacts'),
  reporter: [['list'], ['json', { outputFile: path.join(results, 'results.json') }], ['html', { outputFolder: path.join(results, 'report'), open: 'never' }]],
  use: { baseURL: 'http://127.0.0.1:5185', trace: 'retain-on-failure', screenshot: 'only-on-failure', timezoneId: 'Asia/Bangkok' },
  projects: [{ name: 'desktop', use: { ...devices['Desktop Chrome'] } }, { name: 'mobile', use: { ...devices['iPhone 13'], browserName: 'chromium' } }],
  webServer: selectedApps.map(key => {
    const [app, port] = apps[key];
    return {
      cwd: path.join(root, app),
      command: `node node_modules/vite/bin/vite.js --host 127.0.0.1 --port ${port} --strictPort`,
      url: `http://127.0.0.1:${port}`,
      reuseExistingServer: false,
      timeout: 120000,
      env: {
        VITE_API_BASE_URL: '',
        ONEPORTAL_API_PROXY_TARGET: gateway,
        QUOTING_API_PROXY_TARGET: gateway,
        ...origins,
      },
    };
  }),
});
