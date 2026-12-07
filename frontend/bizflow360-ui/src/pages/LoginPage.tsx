import React, { useState } from 'react';
import { Link, useNavigate, useLocation } from 'react-router-dom';
import {
  Mail,
  Lock,
  LogIn,
  ShieldCheck,
  Building2,
  AlertCircle,
  Eye,
  EyeOff,
  Layers,
  BarChart3,
  GitBranch,
} from 'lucide-react';
import { Input } from '../components/common/Input';
import { Button } from '../components/common/Button';
import { useAuth } from '../context/AuthContext';
import { useToast } from '../context/ToastContext';
import { OrganizationSelectModal } from '../components/auth/OrganizationSelectModal';
import { OnboardOrganizationModal } from '../components/auth/OnboardOrganizationModal';

const featureHighlights = [
  {
    icon: Layers,
    text: 'Manage your business operations.',
  },
  {
    icon: BarChart3,
    text: 'Track customers, teams and performance.',
  },
  {
    icon: GitBranch,
    text: 'Control multiple branches from one platform.',
  },
];

export const LoginPage: React.FC = () => {
  const {
    login,
    isOrgSelectorOpen,
    closeOrgSelector,
    isOrgOnboardingOpen,
    closeOrgOnboarding,
    activeOrganization,
  } = useAuth();

  const navigate = useNavigate();
  const location = useLocation();
  const { success } = useToast();

  const [email, setEmail] = useState('');
  const [password, setPassword] = useState('');
  const [showPassword, setShowPassword] = useState(false);
  const [isSubmitting, setIsSubmitting] = useState(false);
  const [errorMessage, setErrorMessage] = useState<string | null>(null);

  const from = (location.state as { from?: { pathname: string } })?.from?.pathname || '/';

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    if (isSubmitting) return;

    setErrorMessage(null);

    const trimmedEmail = email.trim();
    if (!trimmedEmail || !password) {
      setErrorMessage('Please enter both email and password.');
      return;
    }

    setIsSubmitting(true);
    try {
      const result = await login({ email: trimmedEmail, password });

      if (result.requiresOrganizationSelection) {
        success('Authentication Verified', 'Please select an organization workspace.');
      } else if (result.availableOrganizations.length === 0) {
        success('Account Verified', 'Please onboard your first organization to continue.');
      } else {
        success('Welcome back', `Signed in to ${result.activeOrganization?.name || 'BizFlow360'}.`);
        navigate(from, { replace: true });
      }
    } catch (err: unknown) {
      const msg = err instanceof Error ? err.message : 'Invalid login credentials.';
      setErrorMessage(msg);
    } finally {
      setIsSubmitting(false);
    }
  };

  const handleOrgSelected = () => {
    closeOrgSelector();
    navigate(from, { replace: true });
  };

  const handleOrgOnboarded = () => {
    closeOrgOnboarding();
    navigate(from, { replace: true });
  };

  return (
    <div className="min-h-screen w-full flex flex-col lg:flex-row bg-slate-50 dark:bg-slate-950">
      {/* Left Branding Panel (~48% on desktop) */}
      <aside className="relative lg:w-[48%] w-full overflow-hidden bg-gradient-to-br from-slate-950 via-blue-950 to-indigo-950 text-white px-6 py-10 sm:px-10 lg:px-14 lg:py-14 flex flex-col justify-between">
        {/* Subtle abstract geometric background decoration */}
        <div className="pointer-events-none absolute inset-0 overflow-hidden" aria-hidden="true">
          <div className="absolute -top-24 -left-24 h-80 w-80 rounded-full bg-blue-500/15 blur-3xl" />
          <div className="absolute bottom-[-6rem] right-[-4rem] h-96 w-96 rounded-full bg-indigo-500/15 blur-3xl" />
          <svg
            className="absolute inset-0 h-full w-full opacity-[0.07]"
            xmlns="http://www.w3.org/2000/svg"
          >
            <defs>
              <pattern id="bizflow-grid" width="40" height="40" patternUnits="userSpaceOnUse">
                <path d="M 40 0 L 0 0 0 40" fill="none" stroke="currentColor" strokeWidth="1" />
              </pattern>
            </defs>
            <rect width="100%" height="100%" fill="url(#bizflow-grid)" />
          </svg>
        </div>

        {/* Brand Header */}
        <div className="relative z-10 flex items-center gap-3">
          <div className="w-10 h-10 rounded-xl bg-gradient-to-tr from-blue-500 to-indigo-500 text-white flex items-center justify-center shadow-lg shadow-blue-950/50 ring-1 ring-white/20">
            <Building2 className="w-5 h-5" />
          </div>
          <span className="text-xl font-bold tracking-tight text-white">BizFlow360</span>
        </div>

        {/* Core Value Proposition */}
        <div className="relative z-10 my-10 lg:my-0 max-w-lg">
          <p className="text-xs font-semibold uppercase tracking-widest text-blue-300/90 mb-3">
            Enterprise Multi-Tenant Platform
          </p>
          <h1 className="text-3xl sm:text-4xl lg:text-[2.6rem] font-bold tracking-tight text-white leading-tight">
            One Platform. Every Business.
          </h1>
          <p className="mt-4 text-sm sm:text-base text-slate-300 leading-relaxed">
            BizFlow360 brings your daily business operations, team workflows, and branch oversight
            together in one unified, isolated workspace.
          </p>

          <ul className="mt-8 space-y-4">
            {featureHighlights.map(({ icon: Icon, text }) => (
              <li key={text} className="flex items-start gap-3.5">
                <div className="mt-0.5 flex h-8 w-8 shrink-0 items-center justify-center rounded-lg bg-white/10 ring-1 ring-white/15 text-blue-300">
                  <Icon className="h-4 w-4" />
                </div>
                <span className="text-sm sm:text-[15px] text-slate-100 leading-relaxed pt-1">
                  {text}
                </span>
              </li>
            ))}
          </ul>
        </div>

        {/* Footer Trust Note */}
        <div className="relative z-10 hidden lg:flex items-center gap-2 text-xs text-slate-400">
          <ShieldCheck className="w-4 h-4 text-emerald-400 shrink-0" />
          <span>Tenant-isolated sessions &amp; encrypted token rotation</span>
        </div>
      </aside>

      {/* Right Login Panel (~52% on desktop) */}
      <main className="lg:w-[52%] w-full flex-1 flex flex-col items-center justify-center px-4 py-10 sm:px-8 lg:px-14">
        <div className="w-full max-w-md">
          <div className="bg-white dark:bg-slate-900 rounded-2xl border border-slate-200/90 dark:border-slate-800 shadow-xl shadow-slate-200/60 dark:shadow-none p-7 sm:p-10">
            <div className="mb-7">
              <h2 className="text-2xl font-bold tracking-tight text-slate-900 dark:text-slate-100">
                Welcome back
              </h2>
              <p className="mt-1.5 text-sm text-slate-500 dark:text-slate-400">
                Sign in to continue to BizFlow360.
              </p>
            </div>

            {errorMessage && (
              <div
                role="alert"
                className="mb-6 p-3.5 rounded-xl bg-rose-50 dark:bg-rose-950/30 border border-rose-200 dark:border-rose-900/50 flex items-start gap-2.5 text-xs text-rose-700 dark:text-rose-300"
              >
                <AlertCircle className="w-4 h-4 shrink-0 mt-0.5" />
                <div className="flex-1 leading-relaxed">{errorMessage}</div>
              </div>
            )}

            <form className="space-y-5" onSubmit={handleSubmit} noValidate>
              <Input
                label="Email Address"
                type="email"
                autoComplete="email"
                placeholder="name@company.com"
                value={email}
                onChange={(e) => setEmail(e.target.value)}
                leftIcon={<Mail className="w-4 h-4" />}
                disabled={isSubmitting}
                required
              />

              <Input
                label="Password"
                type={showPassword ? 'text' : 'password'}
                autoComplete="current-password"
                placeholder="Enter your password"
                value={password}
                onChange={(e) => setPassword(e.target.value)}
                leftIcon={<Lock className="w-4 h-4" />}
                disabled={isSubmitting}
                rightIcon={
                  <button
                    type="button"
                    className="cursor-pointer rounded p-0.5 text-slate-400 hover:text-slate-600 dark:hover:text-slate-200 focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-blue-500"
                    onClick={() => setShowPassword((prev) => !prev)}
                    aria-label={showPassword ? 'Hide password' : 'Show password'}
                    aria-pressed={showPassword}
                    disabled={isSubmitting}
                  >
                    {showPassword ? <EyeOff className="w-4 h-4" /> : <Eye className="w-4 h-4" />}
                  </button>
                }
                required
              />

              <Button
                type="submit"
                variant="primary"
                fullWidth
                size="lg"
                isLoading={isSubmitting}
                disabled={isSubmitting}
                leftIcon={<LogIn className="w-4 h-4" />}
                className="mt-2"
              >
                Sign In
              </Button>
            </form>

            <div className="mt-7 pt-6 border-t border-slate-100 dark:border-slate-800 text-center">
              <p className="text-sm text-slate-500 dark:text-slate-400">
                Don't have an account?{' '}
                <Link
                  to="/register"
                  className="font-semibold text-blue-600 dark:text-blue-400 hover:text-blue-700 dark:hover:text-blue-300 hover:underline rounded focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-blue-500 focus-visible:ring-offset-2 dark:focus-visible:ring-offset-slate-900"
                >
                  Create account
                </Link>
              </p>
            </div>
          </div>

          <div className="mt-6 flex lg:hidden items-center justify-center gap-1.5 text-xs text-slate-500 dark:text-slate-400">
            <ShieldCheck className="w-4 h-4 text-emerald-500 shrink-0" />
            <span>Zero-trust in-memory authentication &amp; multi-tenant isolation</span>
          </div>
        </div>
      </main>

      {/* Organization Selection Modal (for multi-org accounts) */}
      <OrganizationSelectModal
        isOpen={isOrgSelectorOpen}
        onClose={handleOrgSelected}
        canDismiss={Boolean(activeOrganization)}
      />

      {/* Organization Onboarding Modal (for 0-org accounts) */}
      <OnboardOrganizationModal
        isOpen={isOrgOnboardingOpen}
        onClose={handleOrgOnboarded}
        canDismiss={Boolean(activeOrganization)}
      />
    </div>
  );
};

export default LoginPage;
