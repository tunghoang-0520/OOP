import React, { createContext, useCallback, useContext, useEffect, useState } from 'react';
import { apiGet, apiPost, apiPut, setUnauthorizedHandler } from '../lib/apiClient';
import type { UserRole } from '../lib/formatters';

export interface UserSession {
  userId: number;
  username: string;
  fullName: string;
  role: UserRole;
}

export interface UserProfile extends UserSession {
  userCode: string;
  phoneNumber?: string | null;
  email?: string | null;
  address?: string | null;
}

export interface UpdateProfileInput {
  fullName: string;
  phoneNumber?: string | null;
  email?: string | null;
  address?: string | null;
}

interface AuthContextValue {
  user: UserSession | null;
  profile: UserProfile | null;
  avatarUrl: string | null;
  loading: boolean;
  login: (username: string, password: string) => Promise<UserSession>;
  logout: () => Promise<void>;
  getOwnProfile: () => Promise<UserProfile>;
  updateOwnProfile: (input: UpdateProfileInput) => Promise<UserProfile>;
  updateAvatar: (dataUrl: string | null) => void;
  changeOwnPassword: (currentPassword: string, newPassword: string) => Promise<void>;
  hasRole: (...roles: UserRole[]) => boolean;
}

const AuthContext = createContext<AuthContextValue | null>(null);

function getAvatarStorageKey(userId: number) {
  return `pharmcare_avatar_${userId}`;
}

export function AuthProvider({ children }: { children: React.ReactNode }) {
  const [user, setUser] = useState<UserSession | null>(null);
  const [profile, setProfile] = useState<UserProfile | null>(null);
  const [avatarUrl, setAvatarUrl] = useState<string | null>(null);
  const [loading, setLoading] = useState(true);

  useEffect(() => {
    if (!user) {
      setAvatarUrl(null);
      setProfile(null);
      return;
    }
    try {
      setAvatarUrl(localStorage.getItem(getAvatarStorageKey(user.userId)));
    } catch {
      setAvatarUrl(null);
    }
  }, [user?.userId]);

  useEffect(() => {
    setUnauthorizedHandler(() => {
      setUser(null);
      setProfile(null);
    });
    apiGet<UserSession>('/api/auth/me')
      .then((me) => setUser(me))
      .catch(() => setUser(null))
      .finally(() => setLoading(false));

    return () => setUnauthorizedHandler(null);
  }, []);

  const login = useCallback(async (username: string, password: string) => {
    const session = await apiPost<UserSession>('/api/auth/login', { username, password });
    setProfile(null);
    setUser(session);
    return session;
  }, []);

  const logout = useCallback(async () => {
    try {
      await apiPost('/api/auth/logout');
    } finally {
      setUser(null);
      setProfile(null);
    }
  }, []);

  const getOwnProfile = useCallback(async () => {
    const loaded = await apiGet<UserProfile>('/api/auth/profile');
    setProfile(loaded);
    setUser((prev) =>
      prev && prev.userId === loaded.userId ? { ...prev, fullName: loaded.fullName, role: loaded.role } : prev
    );
    return loaded;
  }, []);

  const updateOwnProfile = useCallback(async (input: UpdateProfileInput) => {
    const updated = await apiPut<UserProfile>('/api/auth/profile', input);
    setProfile(updated);
    setUser((prev) =>
      prev ? { ...prev, fullName: updated.fullName, role: updated.role } : prev
    );
    return updated;
  }, []);

  const updateAvatar = useCallback(
    (dataUrl: string | null) => {
      if (!user) return;
      try {
        const key = getAvatarStorageKey(user.userId);
        if (dataUrl) {
          localStorage.setItem(key, dataUrl);
        } else {
          localStorage.removeItem(key);
        }
      } catch {
        // Ignore storage quota errors
      }
      setAvatarUrl(dataUrl);
    },
    [user]
  );

  const changeOwnPassword = useCallback(async (currentPassword: string, newPassword: string) => {
    await apiPost('/api/auth/change-password', { currentPassword, newPassword });
  }, []);

  const hasRole = useCallback(
    (...roles: UserRole[]) => {
      if (!user) return false;
      return roles.includes(user.role);
    },
    [user]
  );

  return (
    <AuthContext.Provider
      value={{ user, profile, avatarUrl, loading, login, logout, getOwnProfile, updateOwnProfile, updateAvatar, changeOwnPassword, hasRole }}
    >
      {children}
    </AuthContext.Provider>
  );
}

export function useAuth(): AuthContextValue {
  const ctx = useContext(AuthContext);
  if (!ctx) {
    throw new Error('useAuth phải được dùng bên trong AuthProvider');
  }
  return ctx;
}
