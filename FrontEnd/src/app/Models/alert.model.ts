export type AlertSeverity = 'critical' | 'warning' | 'info';
export type AlertStatusFilter = 'all' | 'read' | 'unread';

export interface Alert {
  id: number;
  message: string;
  severity: AlertSeverity;
  recommendation?: string | null;
  isRead: boolean;
  createdAt: string;
  detectedAgo: string;
}