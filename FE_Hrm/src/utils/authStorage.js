const sessions = new Map();
const storageKey = workspace => 'oneportal:hrm:session:' + workspace;

export function readToken(workspace) {
  try { return window.sessionStorage.getItem(storageKey(workspace)) ?? sessions.get(workspace) ?? ''; }
  catch { return sessions.get(workspace) ?? ''; }
}

export function writeToken(workspace, token) {
  if (token) sessions.set(workspace, token);
  else sessions.delete(workspace);

  try {
    if (token) window.sessionStorage.setItem(storageKey(workspace), token);
    else window.sessionStorage.removeItem(storageKey(workspace));
  } catch { /* An embedded browser can block session storage. */ }
}
