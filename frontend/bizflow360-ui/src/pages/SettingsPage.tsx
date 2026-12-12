import React from 'react';
import { useNavigate } from 'react-router-dom';
import {
  Settings,
  User,
  Building2,
  Shield,
  Sun,
  Moon,
  Monitor,
  ArrowLeftRight,
  LogOut,
  Check,
} from 'lucide-react';
import { Card } from '../components/common/Card';
import { Button } from '../components/common/Button';
import { Badge } from '../components/common/Badge';
import { useTheme } from '../context/ThemeContext';
import { useAuth } from '../context/AuthContext';
import { useToast } from '../context/ToastContext';
import { Input } from '../components/common/Input';
import { coreSaasService } from '../api/services/coreSaasService';

export const SettingsPage: React.FC = () => {
  const { theme, setTheme, resolvedTheme } = useTheme();
  const {
    user,
    activeOrganization,
    availableOrganizations,
    openOrgSelector,
    logout,
  } = useAuth();
  const { info, success, error: showError } = useToast();
  const navigate = useNavigate();
  const [currentPassword, setCurrentPassword] = React.useState('');
  const [newPassword, setNewPassword] = React.useState('');
  const [changingPassword, setChangingPassword] = React.useState(false);

  const handleChangePassword = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!currentPassword || newPassword.length < 8) {
      showError('Validation error', 'New password must be at least 8 characters.');
      return;
    }
    setChangingPassword(true);
    try {
      await coreSaasService.changePassword(currentPassword, newPassword);
      success('Password updated', 'Your password has been changed.');
      setCurrentPassword('');
      setNewPassword('');
    } catch (err) {
      showError('Password change failed', err instanceof Error ? err.message : 'Unable to change password.');
    } finally {
      setChangingPassword(false);
    }
  };

  const handleSignOut = async () => {
    await logout();
    info('Session signed out', 'You have been safely signed out of BizFlow360.');
    navigate('/login');
  };

  const accountRole = user?.isPlatformAdmin
    ? 'Platform Administrator'
    : activeOrganization?.role || 'Member';

  return (
    <div className="space-y-6 max-w-4xl">
      {/* Header */}
      <div>
        <h1 className="text-2xl font-bold tracking-tight text-slate-900 dark:text-slate-100 flex items-center gap-2.5">
          <Settings className="w-6 h-6 text-blue-600" />
          Settings &amp; Profile
        </h1>
        <p className="text-sm text-slate-500 dark:text-slate-400 mt-1">
          Review your authenticated account details, active workspace context, and appearance preferences.
        </p>
      </div>

      {/* Account Profile */}
      <Card
        className="bg-white dark:bg-slate-900 border-slate-200/90 dark:border-slate-800"
        title="Account Profile"
        description="Authenticated user identity from your active session."
      >
        {user ? (
          <div className="grid grid-cols-1 sm:grid-cols-3 gap-4 text-sm">
            <div className="p-3.5 rounded-xl bg-slate-50/80 dark:bg-slate-800/40 border border-slate-200/70 dark:border-slate-800">
              <div className="flex items-center gap-1.5 text-xs font-medium text-slate-500 dark:text-slate-400">
                <User className="w-3.5 h-3.5" />
                <span>Full Name</span>
              </div>
              <p className="mt-1 font-semibold text-slate-900 dark:text-slate-100 truncate">
                {user.fullName}
              </p>
            </div>

            <div className="p-3.5 rounded-xl bg-slate-50/80 dark:bg-slate-800/40 border border-slate-200/70 dark:border-slate-800">
              <p className="text-xs font-medium text-slate-500 dark:text-slate-400">Email Address</p>
              <p className="mt-1 font-semibold text-slate-900 dark:text-slate-100 truncate">
                {user.email}
              </p>
            </div>

            <div className="p-3.5 rounded-xl bg-slate-50/80 dark:bg-slate-800/40 border border-slate-200/70 dark:border-slate-800">
              <p className="text-xs font-medium text-slate-500 dark:text-slate-400">Role</p>
              <p className="mt-1 font-semibold text-slate-900 dark:text-slate-100">
                {accountRole}
              </p>
            </div>
          </div>
        ) : (
          <p className="text-xs text-slate-500 dark:text-slate-400">
            No authenticated user profile loaded.
          </p>
        )}
      </Card>

      {/* Workspace Information */}
      <Card
        className="bg-white dark:bg-slate-900 border-slate-200/90 dark:border-slate-800"
        title="Workspace Information"
        description="Currently scoped organization context."
        action={
          availableOrganizations.length > 0 ? (
            <Button
              size="sm"
              variant="outline"
              leftIcon={<ArrowLeftRight className="w-3.5 h-3.5" />}
              onClick={openOrgSelector}
            >
              Switch Workspace
            </Button>
          ) : undefined
        }
      >
        {activeOrganization ? (
          <div className="grid grid-cols-1 sm:grid-cols-3 gap-4 text-sm">
            <div className="p-3.5 rounded-xl bg-slate-50/80 dark:bg-slate-800/40 border border-slate-200/70 dark:border-slate-800">
              <div className="flex items-center gap-1.5 text-xs font-medium text-slate-500 dark:text-slate-400">
                <Building2 className="w-3.5 h-3.5" />
                <span>Organization Name</span>
              </div>
              <p className="mt-1 font-semibold text-slate-900 dark:text-slate-100 truncate">
                {activeOrganization.name}
              </p>
            </div>

            <div className="p-3.5 rounded-xl bg-slate-50/80 dark:bg-slate-800/40 border border-slate-200/70 dark:border-slate-800">
              <p className="text-xs font-medium text-slate-500 dark:text-slate-400">Workspace Slug</p>
              <p className="mt-1 font-mono text-xs font-semibold text-slate-800 dark:text-slate-200 truncate">
                /{activeOrganization.slug}
              </p>
            </div>

            <div className="p-3.5 rounded-xl bg-slate-50/80 dark:bg-slate-800/40 border border-slate-200/70 dark:border-slate-800">
              <p className="text-xs font-medium text-slate-500 dark:text-slate-400">Membership Role</p>
              <p className="mt-1 font-semibold text-slate-900 dark:text-slate-100">
                {activeOrganization.role}
              </p>
            </div>
          </div>
        ) : (
          <p className="text-xs text-slate-500 dark:text-slate-400">
            No active workspace selected.
          </p>
        )}
      </Card>

      {/* Preferences (Theme) */}
      <Card
        className="bg-white dark:bg-slate-900 border-slate-200/90 dark:border-slate-800"
        title="Appearance Preferences"
        description="Theme selection applies immediately in this browser."
      >
        <div className="space-y-4">
          <div className="grid grid-cols-1 sm:grid-cols-3 gap-3">
            {[
              { id: 'light' as const, label: 'Light Theme', desc: 'Crisp light workspace', icon: Sun },
              { id: 'dark' as const, label: 'Dark Theme', desc: 'Low-glare slate mode', icon: Moon },
              { id: 'system' as const, label: 'System Default', desc: 'Match OS preference', icon: Monitor },
            ].map((option) => {
              const Icon = option.icon;
              const isSelected = theme === option.id;

              return (
                <button
                  key={option.id}
                  type="button"
                  aria-pressed={isSelected}
                  onClick={() => setTheme(option.id)}
                  className={`p-4 rounded-xl border text-left transition-all focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-blue-600 focus-visible:ring-offset-2 dark:focus-visible:ring-offset-slate-900 ${
                    isSelected
                      ? 'border-blue-600 ring-1 ring-blue-600/20 bg-blue-50/50 dark:bg-blue-950/30'
                      : 'border-slate-200 dark:border-slate-800 hover:border-blue-300 dark:hover:border-slate-700 bg-white dark:bg-slate-900'
                  }`}
                >
                  <div className="flex items-center justify-between mb-1.5">
                    <span className="inline-flex items-center gap-2 text-xs font-semibold text-slate-800 dark:text-slate-200">
                      <Icon className="w-4 h-4 text-blue-600 dark:text-blue-400" />
                      {option.label}
                    </span>
                    {isSelected && (
                      <span className="inline-flex items-center gap-0.5 text-[10px] font-semibold text-blue-700 dark:text-blue-300 bg-blue-100 dark:bg-blue-900/50 px-2 py-0.5 rounded-full">
                        <Check className="w-3 h-3" /> Active
                      </span>
                    )}
                  </div>
                  <p className="text-[11px] text-slate-500 dark:text-slate-400">{option.desc}</p>
                </button>
              );
            })}
          </div>

          <p className="text-xs text-slate-500 dark:text-slate-400">
            Active appearance: <strong className="text-slate-700 dark:text-slate-200 uppercase">{resolvedTheme}</strong>
          </p>
        </div>
      </Card>

      {/* Security */}
      <Card
        className="bg-white dark:bg-slate-900 border-slate-200/90 dark:border-slate-800"
        title="Session &amp; Security"
        description="Active authentication and tenant-isolation safeguards."
        action={<Badge variant="success" dot>Active</Badge>}
      >
        <div className="space-y-3 text-xs text-slate-600 dark:text-slate-400">
          <div className="flex items-center justify-between p-3.5 rounded-xl bg-slate-50 dark:bg-slate-800/50 border border-slate-200/60 dark:border-slate-800">
            <div className="flex items-center gap-2.5">
              <Shield className="w-4 h-4 text-emerald-600 dark:text-emerald-400 shrink-0" />
              <span>In-Memory Token Storage &amp; Refresh Rotation</span>
            </div>
            <span className="font-semibold text-emerald-700 dark:text-emerald-400">Enabled</span>
          </div>

          <div className="flex items-center justify-between p-3.5 rounded-xl bg-slate-50 dark:bg-slate-800/50 border border-slate-200/60 dark:border-slate-800">
            <div className="flex items-center gap-2.5">
              <Building2 className="w-4 h-4 text-blue-600 dark:text-blue-400 shrink-0" />
              <span>Server-Verified Organization Claim Isolation</span>
            </div>
            <span className="font-semibold text-blue-700 dark:text-blue-400">Enforced</span>
          </div>

          <div className="pt-2 flex justify-end">
            <Button
              variant="outline"
              size="sm"
              leftIcon={<LogOut className="w-4 h-4 text-rose-600" />}
              onClick={handleSignOut}
              className="text-rose-600 border-rose-200 hover:bg-rose-50 dark:border-rose-900/50 dark:hover:bg-rose-950/30"
            >
              Sign Out of Session
            </Button>
          </div>
        </div>
      </Card>

      <Card
        className="bg-white dark:bg-slate-900 border-slate-200/90 dark:border-slate-800"
        title="Change Password"
        description="Update your BizFlow360 account password."
      >
        <form onSubmit={handleChangePassword} className="grid grid-cols-1 sm:grid-cols-2 gap-4">
          <Input
            label="Current Password"
            type="password"
            value={currentPassword}
            onChange={(e) => setCurrentPassword(e.target.value)}
            required
          />
          <Input
            label="New Password"
            type="password"
            value={newPassword}
            onChange={(e) => setNewPassword(e.target.value)}
            required
          />
          <div className="sm:col-span-2 flex justify-end">
            <Button type="submit" variant="primary" size="sm" disabled={changingPassword}>
              {changingPassword ? 'Updating...' : 'Update Password'}
            </Button>
          </div>
        </form>
      </Card>
    </div>
  );
};

export default SettingsPage;
