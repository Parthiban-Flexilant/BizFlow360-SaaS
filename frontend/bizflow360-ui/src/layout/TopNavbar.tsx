import React from 'react';
import { Menu, Sun, Moon, Building } from 'lucide-react';
import { useTheme } from '../context/ThemeContext';
import { useAuth } from '../context/AuthContext';
import { NotificationDropdown } from './NotificationDropdown';
import { UserProfileDropdown } from './UserProfileDropdown';
import { ConnectionStatusBadge } from '../components/common/ConnectionStatusBadge';

interface TopNavbarProps {
  onOpenMobileNav: () => void;
}

export const TopNavbar: React.FC<TopNavbarProps> = ({ onOpenMobileNav }) => {
  const { resolvedTheme, toggleTheme } = useTheme();
  const { activeOrganization, openOrgSelector } = useAuth();

  return (
    <header className="h-16 px-4 sm:px-6 border-b border-slate-200 dark:border-slate-800 bg-white/80 dark:bg-slate-900/80 backdrop-blur-md sticky top-0 z-20 flex items-center justify-between gap-4">
      {/* Left side: mobile hamburger + active workspace badge */}
      <div className="flex items-center gap-3 flex-1 min-w-0">
        <button
          type="button"
          onClick={onOpenMobileNav}
          className="lg:hidden p-2 rounded-lg text-slate-500 hover:text-slate-900 dark:text-slate-400 dark:hover:text-slate-100 hover:bg-slate-100 dark:hover:bg-slate-800 transition-colors cursor-pointer focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-blue-600"
          aria-label="Open mobile menu"
        >
          <Menu className="w-5 h-5" />
        </button>

        {/* Active Workspace Badge */}
        <button
          type="button"
          onClick={openOrgSelector}
          className="flex items-center gap-1.5 px-3 py-1.5 rounded-full text-xs font-medium bg-blue-50 dark:bg-blue-950/60 border border-blue-200 dark:border-blue-800 text-blue-700 dark:text-blue-300 shrink-0 hover:bg-blue-100 dark:hover:bg-blue-900/50 transition-colors cursor-pointer focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-blue-600 max-w-[200px] sm:max-w-xs"
          title="Click to view or switch active workspace"
        >
          <Building className="w-3.5 h-3.5 shrink-0" />
          <span className="truncate">{activeOrganization?.name || 'No Workspace'}</span>
        </button>
      </div>

      {/* Right side: Backend connection indicator, theme toggle, notifications, profile */}
      <div className="flex items-center gap-1 sm:gap-2">
        {/* Real-time backend connection status badge with details popover */}
        <ConnectionStatusBadge />

        {/* Theme toggle */}
        <button
          type="button"
          onClick={toggleTheme}
          className="p-2 rounded-lg text-slate-500 hover:text-slate-900 dark:text-slate-400 dark:hover:text-slate-100 hover:bg-slate-100 dark:hover:bg-slate-800 transition-colors cursor-pointer focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-blue-600"
          aria-label="Toggle light/dark theme"
          title={`Switch to ${resolvedTheme === 'dark' ? 'Light' : 'Dark'} mode`}
        >
          {resolvedTheme === 'dark' ? (
            <Moon className="w-5 h-5 text-amber-400" />
          ) : (
            <Sun className="w-5 h-5 text-amber-500" />
          )}
        </button>

        {/* Notification dropdown */}
        <NotificationDropdown />

        {/* Vertical divider */}
        <div className="h-6 w-px bg-slate-200 dark:bg-slate-800 mx-1 hidden sm:block" />

        {/* User profile dropdown */}
        <UserProfileDropdown />
      </div>
    </header>
  );
};
