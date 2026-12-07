// Common TypeScript definitions for BizFlow 360 UI

export type Theme = 'light' | 'dark' | 'system';

export type ToastType = 'success' | 'error' | 'warning' | 'info';

export interface ToastItem {
  id: string;
  type: ToastType;
  title: string;
  message?: string;
  duration?: number;
}

export interface UserProfile {
  id: string;
  fullName: string;
  email: string;
  avatarUrl?: string;
  role: string;
  organizationName: string;
  branchName: string;
}

export interface AppNotification {
  id: string;
  title: string;
  message: string;
  timestamp: string;
  read: boolean;
  type: 'info' | 'success' | 'warning' | 'critical';
  link?: string;
}

export interface NavItem {
  label: string;
  path: string;
  iconName: string;
  badge?: string | number;
  badgeVariant?: 'brand' | 'neutral' | 'success' | 'warning' | 'danger';
  comingSoon?: boolean;
  children?: { label: string; path: string }[];
}

export interface NavSection {
  title: string;
  items: NavItem[];
}
