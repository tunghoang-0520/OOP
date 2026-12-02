import React from 'react';
import { Navigate } from 'react-router-dom';
import { useAuth } from '../../context/AuthContext';
import type { UserRole } from '../../lib/formatters';
import { getAllowedRolesFromMatrix, useRbacMatrix } from '../system/useRbacMatrix';

export function RoleRouteGuard({
  allowedRoles,
  featureKey,
  children,
}: {
  allowedRoles?: UserRole[];
  featureKey?: string;
  children: React.ReactNode;
}) {
  const { user, loading } = useAuth();
  const { data: matrix } = useRbacMatrix();

  if (loading) {
    return (
      <div className="min-h-screen flex items-center justify-center bg-surface text-sm text-outline">
        Đang kiểm tra phiên đăng nhập...
      </div>
    );
  }

  if (!user) {
    return <Navigate to="/login" replace />;
  }

  const effectiveAllowedRoles = getAllowedRolesFromMatrix(matrix?.entries, featureKey, allowedRoles);

  if (effectiveAllowedRoles && !effectiveAllowedRoles.includes(user.role)) {
    return <Navigate to="/" replace />;
  }

  return <>{children}</>;
}
