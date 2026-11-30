import { createContext, useCallback, useContext, useEffect, useState } from 'react';
import { authApi, decodeJwt, normalizeUser, session } from '../api/client.js';

const AuthContext = createContext(null);
export const useAuth = () => useContext(AuthContext);

// Saved sessions are only trusted while the JWT has not expired.
function restoreUser() {
  const token = session.token();
  if (!token) return null;
  const { exp } = decodeJwt(token);
  if (exp && exp * 1000 < Date.now()) {
    session.clear();
    return null;
  }
  return session.user();
}

export function AuthProvider({ children }) {
  const [user, setUser] = useState(restoreUser);

  const clearSession = useCallback(() => {
    session.clear();
    setUser(null);
  }, []);

  // Calls POST /auth/logout, then always clears the local session.
  const logout = useCallback(async () => {
    try {
      await authApi.logout();
    } catch {
      /* the token may already be invalid; log out locally anyway */
    }
    clearSession();
  }, [clearSession]);

  // Any API call that comes back 401 clears the session.
  useEffect(() => {
    window.addEventListener('auth:expired', clearSession);
    return () => window.removeEventListener('auth:expired', clearSession);
  }, [clearSession]);

  const finishAuth = (res) => {
    const token = res.token ?? res.accessToken ?? res.jwt;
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
