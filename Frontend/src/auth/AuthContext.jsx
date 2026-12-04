import { createContext, useCallback, useContext, useEffect, useState } from 'react';
import { authApi, decodeJwt, normalizeUser, session, SESSION_STORAGE_EVENT } from '../api/client.js';

const AuthContext = createContext(null);
export const useAuth = () => useContext(AuthContext);

// Saved sessions are only trusted while the JWT has not expired.
function restoreUser() {
  const token = session.token();
  if (!token) return null;
  const { exp } = decodeJwt(token);
  if (exp && exp * 1000 < Date.now()) {
    session.clear(token);
    return null;
  }
  return session.user();
}

export function AuthProvider({ children }) {
  const [user, setUser] = useState(restoreUser);

  const clearSession = useCallback((expectedToken) => {
    if (session.clear(expectedToken)) setUser(null);
  }, []);

  // Calls POST /auth/logout and clears only the session that initiated it.
  const logout = useCallback(async () => {
    const token = session.token();
    try {
      await authApi.logout();
    } catch {
      /* the token may already be invalid; log out locally anyway */
    }
    if (session.token() === token) clearSession(token);
  }, [clearSession]);

  // Only expire the session used by the request that received the 401.
  useEffect(() => {
    const handleExpiredSession = (event) => {
      const expiredToken = event.detail?.token;
      if (expiredToken && session.token() === expiredToken) clearSession(expiredToken);
    };
    const handleStorageChange = () => setUser(session.user());
    window.addEventListener('auth:expired', handleExpiredSession);
    window.addEventListener(SESSION_STORAGE_EVENT, handleStorageChange);
    return () => {
      window.removeEventListener('auth:expired', handleExpiredSession);
      window.removeEventListener(SESSION_STORAGE_EVENT, handleStorageChange);
    };
  }, [clearSession]);

  const finishAuth = (res) => {
    const token = res?.token ?? res?.accessToken ?? res?.jwt;
    if (!token) throw new Error('The server did not return a token.');
    const next = normalizeUser(res, token);
    session.save(token, next);
    setUser(next);
    return next;
  };

  const login = useCallback(async (data) => finishAuth(await authApi.login(data)), []);
  const register = useCallback(async (data) => finishAuth(await authApi.register(data)), []);

  const isAdmin = !!user?.roles?.some((r) => String(r).toLowerCase() === 'admin');

  return (
    <AuthContext.Provider value={{ user, loading: false, isAdmin, login, register, logout }}>
      {children}
    </AuthContext.Provider>
  );
}
