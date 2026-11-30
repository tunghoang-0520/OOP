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
    try {
      const [alertList, metricSnap] = await Promise.all([
        apiGet<InventoryAlertItem[]>('/api/events/alerts'),
        apiGet<DashboardMetricsSnapshot>('/api/events/metrics'),
      ]);
      setAlerts(alertList);
      setMetrics(metricSnap);
    } catch {
      // Bỏ qua lỗi mạng tạm thời
    }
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
        // Ignore malformed heartbeat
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
