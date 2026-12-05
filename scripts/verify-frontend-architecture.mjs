import { readdir, readFile } from 'node:fs/promises';
import path from 'node:path';
import { fileURLToPath } from 'node:url';

const root = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..');
const apps = ['FE_TemplateLandingPage', 'FE_Quoting', 'FE_Tenant', 'FE_Portal', 'FE_PhotoPrint', 'FE_VirtualFit', 'FE_Travel', 'FE_Restaurant', 'FE_Hrm', 'FE_Reelmark'];
async function walk(directory) {
  const entries = await readdir(directory, { withFileTypes: true });
  return (await Promise.all(entries.map(entry => entry.isDirectory() ? walk(path.join(directory, entry.name)) : path.join(directory, entry.name)))).flat();
}
const failures = [];
for (const app of apps) {
  const files = (await walk(path.join(root, app, 'src'))).filter(file => /\.[jt]sx?$/.test(file));
  for (const file of files) {
    const content = await readFile(file, 'utf8');
    if (/(?:from\s*|import\s*\()['"](?:[^'"]*\.\.\/)+(?:FE_TemplateLandingPage|FE_Quoting|FE_Tenant|FE_Portal|FE_PhotoPrint|FE_VirtualFit|FE_Travel|FE_Restaurant|FE_Hrm|FE_Reelmark)\//.test(content)) failures.push(`${app}: cross-app source import in ${path.relative(root, file)}`);
    if (/src[\\/]components[\\/](WorkspaceGate|WorkspaceMembers|MemberPanel)/.test(file) && /\b(?:fetch|axios)\s*\(/.test(content)) failures.push(`${app}: component bypasses API layer in ${path.relative(root, file)}`);
  }
  if (!['FE_Tenant', 'FE_Portal'].includes(app)) {
    const clientPath = app === 'FE_Reelmark' ? 'src/services/reelmark-service.js' : ['FE_Travel', 'FE_Restaurant'].includes(app) ? 'src/api/client.js' : 'src/api/axios.js';
    const client = await readFile(path.join(root, app, clientPath), 'utf8');
    if (!client.includes('scopeRequest') || !client.includes('assertCurrentScope')) failures.push(`${app}: missing scoped request/response boundary`);
  }
  const manifest = JSON.parse(await readFile(path.join(root, app, 'package.json'), 'utf8'));
  if (!manifest.scripts.test || !manifest.scripts.build) failures.push(`${app}: missing verification command`);
}
if (failures.length) { process.stderr.write(failures.join('\n') + '\n'); process.exitCode = 1; }
else process.stdout.write(`Frontend architecture verified: ${apps.join(', ')}\n`);
