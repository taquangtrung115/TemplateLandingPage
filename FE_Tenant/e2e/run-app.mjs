import { spawnSync } from 'node:child_process';
import { createRequire } from 'node:module';

const [app, ...options] = process.argv.slice(2);
if (!app || app.startsWith('-')) {
  console.error('Usage: npm run test:e2e:app -- <app> [Playwright options]');
  process.exit(1);
}

const require = createRequire(import.meta.url);
const result = spawnSync(process.execPath, [require.resolve('@playwright/test/cli'), 'test', ...options], {
  env: { ...process.env, ONEPORTAL_E2E_APP: app },
  stdio: 'inherit',
});
if (result.error) throw result.error;
process.exitCode = result.status ?? 1;
