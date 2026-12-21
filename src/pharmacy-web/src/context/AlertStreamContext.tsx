import React, { createContext, useCallback, useContext, useEffect, useState } from 'react';
import { apiGet } from '../lib/apiClient';
import { useAuth } from './AuthContext';

export interface InventoryAlertItem {
  category: string;
  severity: 'Info' | 'Warning' | 'Critical';
  drugId: number;
  title: string;
  message: string;
  occurredAt: string;
}

export interface DashboardMetricsSnapshot {
  completedInvoiceCount: number;
  cancelledInvoiceCount: number;
  totalCompletedRevenue: number;
  totalCancelledAmount: number;
  netSessionRevenue: number;
  lastUpdatedAt: string | null;
  recentActivities?: string[];
}

interface AlertStreamContextValue {
  alerts: InventoryAlertItem[];
  metrics: DashboardMetricsSnapshot | null;
  refreshNow: () => Promise<void>;
}

const AlertStreamContext = createContext<AlertStreamContextValue | null>(null);

export function AlertStreamProvider({ children }: { children: React.ReactNode }) {
  const { user } = useAuth();
  const [alerts, setAlerts] = useState<InventoryAlertItem[]>([]);
  const [metrics, setMetrics] = useState<DashboardMetricsSnapshot | null>(null);

  const refreshNow = useCallback(async () => {
    if (!user) return;

    const loadAlerts = async () => {
      try {
        const alertList = await apiGet<InventoryAlertItem[]>('/api/events/alerts');
        setAlerts(alertList);
      } catch (err) {
        // Bỏ qua lỗi mạng tạm thời
        console.warn('Không thể tải cảnh báo tồn kho:', err);
      }
    };

    const loadMetrics = async () => {
      if (user.role !== 'Admin' && user.role !== 'Pharmacist') {
        setMetrics(null);
        return;
      }
      try {
        const metricSnap = await apiGet<DashboardMetricsSnapshot>('/api/events/metrics');
        setMetrics(metricSnap);
      } catch (err) {
        // Bỏ qua lỗi mạng tạm thời
        console.warn('Không thể tải chỉ số tổng quan:', err);
      }
    };

    await Promise.all([loadAlerts(), loadMetrics()]);
  }, [user]);

  useEffect(() => {
    if (!user) {
      setAlerts([]);
      setMetrics(null);
      return;
    }

    refreshNow();

    const eventSource = new EventSource('/api/events/stream', { withCredentials: true });
    eventSource.onmessage = (event) => {
      try {
        const parsed = JSON.parse(event.data) as { eventName?: string };
        if (parsed.eventName === 'alerts-updated' || parsed.eventName === 'metrics-updated') {
          refreshNow();
        }
      } catch {
        // Ignore malformed or non-JSON SSE heartbeat frames
      }
    };

    return () => {
      eventSource.close();
    };
  }, [user, refreshNow]);

  return (
    <AlertStreamContext.Provider value={{ alerts, metrics, refreshNow }}>
      {children}
    </AlertStreamContext.Provider>
  );
}

export function useAlertStream(): AlertStreamContextValue {
  const ctx = useContext(AlertStreamContext);
  if (!ctx) {
    throw new Error('useAlertStream phải được dùng bên trong AlertStreamProvider');
  }
  return ctx;
}
