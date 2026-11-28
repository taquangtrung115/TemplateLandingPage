import { createContext, useContext, useState } from 'react';
import { authApi } from '../api/hrm-api';
import { useResource } from '../hooks/use-resource';
import { readToken, writeToken } from '../utils/authStorage';
import { workspaceKey } from '../utils/tenantScope';

const Auth = createContext(null);
export const useAuth = () => useContext(Auth);

export function AuthProvider({ children }) {
  const key = workspaceKey();
  const [token, setToken] = useState(() => readToken(key));
  const session = useResource(async signal => {
    const [account, context] = await Promise.all([authApi.account(signal), authApi.context(signal)]);
    return { account, context };
  }, token, Boolean(token && key));

  async function login(values, signal) {
    const result = await authApi.login(values, signal);
    if (!result.token) throw new Error('Máy chủ chưa trả về phiên đăng nhập.');
    writeToken(key, result.token);
    setToken(result.token);
  }

  function logout() {
    writeToken(key, '');
    setToken('');
  }

  const account = session.data?.account;
  const context = session.data?.context;
  const role = context?.appKey === 'hrm' ? context.role : null;
  return <Auth.Provider value={{ key, token, login, logout, account, context, role, session }}>{children}</Auth.Provider>;
}
