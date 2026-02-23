import React, { createContext, useCallback, useContext, useEffect, useState } from 'react';
import { api } from '../api/client';

type User = { email: string; role: 'admin' | 'customer'; name?: string; phone?: string };

type AuthState = {
  user: User | null;
  token: string | null;
  loading: boolean;
  login: (email: string, password: string, role: 'admin' | 'customer') => Promise<void>;
  signup: (name: string, email: string, password: string, phone: string) => Promise<void>;
  logout: () => void;
};

const AuthContext = createContext<AuthState | null>(null);

const TOKEN_KEY = 'lms_token';
const USER_KEY = 'lms_user';

export function AuthProvider({ children }: { children: React.ReactNode }) {
  const [user, setUser] = useState<User | null>(() => {
    try {
      const u = typeof localStorage !== 'undefined' ? localStorage.getItem(USER_KEY) : null;
      return u ? JSON.parse(u) : null;
    } catch { return null; }
  });
  const [token, setToken] = useState<string | null>(() => {
    try {
      const t = typeof localStorage !== 'undefined' ? localStorage.getItem(TOKEN_KEY) : null;
      return t && t.trim() ? t : null;
    } catch { return null; }
  });
  const [loading, setLoading] = useState(false);

  const logout = useCallback(() => {
    setToken(null);
    setUser(null);
    localStorage.removeItem(TOKEN_KEY);
    localStorage.removeItem(USER_KEY);
  }, []);

  const login = useCallback(async (email: string, password: string, role: 'admin' | 'customer') => {
    const path = role === 'admin' ? '/api/admin/login' : '/api/customer/login';
    const res = await api.post<{ success: boolean; token: string; email?: string; name?: string; phone?: string }>(
      path,
      { email, password }
    );
    const tokenValue = res.token && String(res.token).trim() ? res.token : null;
    if (!tokenValue) throw new Error('No token received');
    setToken(tokenValue);
    const u: User = {
      email: res.email ?? email,
      role,
      name: res.name ?? undefined,
      phone: res.phone ?? undefined,
    };
    setUser(u);
    localStorage.setItem(TOKEN_KEY, tokenValue);
    localStorage.setItem(USER_KEY, JSON.stringify(u));
  }, []);

  const signup = useCallback(async (name: string, email: string, password: string, phone: string) => {
    const res = await api.post<{ success: boolean; token: string; name: string; phone?: string }>(
      '/api/customer/signup',
      { name, email, password, phone }
    );
    const tokenValue = res.token && String(res.token).trim() ? res.token : null;
    if (!tokenValue) throw new Error('No token received');
    setToken(tokenValue);
    const u: User = { email, role: 'customer', name: res.name, phone: res.phone };
    setUser(u);
    localStorage.setItem(TOKEN_KEY, tokenValue);
    localStorage.setItem(USER_KEY, JSON.stringify(u));
  }, []);

  return (
    <AuthContext.Provider value={{ user, token, loading, login, signup, logout }}>
      {children}
    </AuthContext.Provider>
  );
}

export function useAuth() {
  const ctx = useContext(AuthContext);
  if (!ctx) throw new Error('useAuth must be used within AuthProvider');
  return ctx;
}
