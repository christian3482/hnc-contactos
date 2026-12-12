import { createContext, useContext, useEffect, useState } from 'react';
import { api, resetCsrf, setUnauthorizedHandler } from './api.js';

const AuthContext = createContext(null);
export const useAuth = () => useContext(AuthContext);

export function AuthProvider({ children }) {
  const [user, setUser] = useState(null);
  const [loading, setLoading] = useState(true);

  useEffect(() => {
    setUnauthorizedHandler(() => setUser(null)); // sesión vencida en cualquier llamada -> a /login
    // Persistencia: al recargar o volver otro día, la cookie sigue ahí y /me confirma la sesión.
    api.get('/api/auth/me')
      .then(setUser)
      .catch(() => setUser(null))
      .finally(() => setLoading(false));
  }, []);

  async function login(email, password) {
    const u = await api.post('/api/auth/login', { email, password });
    resetCsrf(); // el token anti-CSRF queda atado al usuario: se pide uno nuevo
    setUser(u);
  }

  async function logout() {
    try { await api.post('/api/auth/logout'); }
    finally { resetCsrf(); setUser(null); }
  }

  return <AuthContext.Provider value={{ user, loading, login, logout }}>{children}</AuthContext.Provider>;
}
