export function notifyPortalNavigation(path) {
  if (window.parent === window) return;
  const local = new URL(window.location.origin);
  local.port = '5176';
  const expected = import.meta.env.VITE_PORTAL_ORIGIN?.trim() || (import.meta.env.DEV ? local.origin : 'https://oneportal-workspace.vercel.app');
  try {
    const url = new URL(expected);
    const localHttp = url.protocol === 'http:' && ['localhost', '127.0.0.1', '[::1]'].includes(url.hostname);
    if (expected === url.origin && (url.protocol === 'https:' || localHttp) && path.startsWith('/t/')) {
      window.parent.postMessage({ type: 'oneportal:navigation', path }, url.origin);
    }
  } catch { /* Invalid configuration still permits standalone navigation. */ }
}
