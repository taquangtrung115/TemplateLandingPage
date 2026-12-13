// Reply only after React has mounted. Never send route, tenant or session data.
if (window.parent !== window) {
  window.addEventListener('message', event => {
    if (event.source !== window.parent || event.origin === 'null' || event.data?.type !== 'oneportal:ping') return;
    const { nonce } = event.data;
    if (typeof nonce !== 'string' || nonce.length > 64 || !document.getElementById('root')?.childElementCount) return;
    window.parent.postMessage({ type: 'oneportal:ready', nonce }, event.origin);
  });
}
