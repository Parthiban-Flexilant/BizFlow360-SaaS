import React, { useRef, useState } from 'react';
import { Link, useNavigate } from 'react-router-dom';
import {
  User,
  Mail,
  Lock,
  UserPlus,
  Building2,
  AlertCircle,
  CheckCircle,
  Eye,
  EyeOff,
  ShieldCheck,
  Layers,
  GitBranch,
  BarChart3,
} from 'lucide-react';
import { Input } from '../components/common/Input';
import { Button } from '../components/common/Button';
import { useAuth } from '../context/AuthContext';
import { useToast } from '../context/ToastContext';

const EMAIL_REGEX = /^[^\s@]+@[^\s@]+\.[^\s@]+$/;

const onboardingHighlights = [
  {
    icon: Layers,
    text: 'Provision your organization workspace in seconds.',
  },
  {
    icon: GitBranch,
    text: 'Manage multiple branches and teams from one place.',
  },
  {
    icon: BarChart3,
    text: 'Track operations, customers, and performance.',
  },
];

export const RegisterPage: React.FC = () => {
  const { register } = useAuth();
  const navigate = useNavigate();
  const { success } = useToast();

  const [firstName, setFirstName] = useState('');
  const [lastName, setLastName] = useState('');
  const [email, setEmail] = useState('');
  const [password, setPassword] = useState('');
  const [confirmPassword, setConfirmPassword] = useState('');
  const [showPassword, setShowPassword] = useState(false);
  const [showConfirmPassword, setShowConfirmPassword] = useState(false);
  const [isSubmitting, setIsSubmitting] = useState(false);
  const isSubmittingRef = useRef(false);
  const [errorMessage, setErrorMessage] = useState<string | null>(null);
  const [isSuccess, setIsSuccess] = useState(false);

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    if (isSubmittingRef.current || isSubmitting) return;

    setErrorMessage(null);

    const trimmedFirst = firstName.trim();
    const trimmedLast = lastName.trim();
    const trimmedEmail = email.trim();

    if (!trimmedFirst || !trimmedLast || !trimmedEmail || !password || !confirmPassword) {
      setErrorMessage('Please fill in all required fields.');
      return;
    }

    if (!EMAIL_REGEX.test(trimmedEmail)) {
      setErrorMessage('Please enter a valid email address.');
      return;
    }

    if (password.length < 8) {
      setErrorMessage('Password must be at least 8 characters in length.');
      return;
    }

    if (!/[A-Z]/.test(password) || !/[a-z]/.test(password) || !/[0-9]/.test(password)) {
      setErrorMessage(
        'Password must be at least 8 characters and include at least one uppercase letter (A-Z), one lowercase letter (a-z), and one number (0-9).'
      );
      return;
    }

    if (password !== confirmPassword) {
      setErrorMessage('Passwords do not match.');
      return;
    }

    isSubmittingRef.current = true;
    setIsSubmitting(true);
    try {
      await register({
        firstName: trimmedFirst,
        lastName: trimmedLast,
        email: trimmedEmail,
        password,
      });

      setIsSuccess(true);
      success('Account Created', 'Registration successful! You can now sign in.');
    } catch (err: unknown) {
      const msg = err instanceof Error ? err.message : 'Registration failed. Please try again.';
      setErrorMessage(msg);
    } finally {
      isSubmittingRef.current = false;
      setIsSubmitting(false);
    }
  };

  return (
    <div className="min-h-screen w-full flex flex-col lg:flex-row bg-slate-50 dark:bg-slate-950">
      {/* Left Branding Panel (~48% on desktop) */}
      <aside className="relative lg:w-[48%] w-full overflow-hidden bg-gradient-to-br from-slate-950 via-blue-950 to-indigo-950 text-white px-6 py-10 sm:px-10 lg:px-14 lg:py-14 flex flex-col justify-between">
        <div className="pointer-events-none absolute inset-0 overflow-hidden" aria-hidden="true">
          <div className="absolute -top-24 -left-24 h-80 w-80 rounded-full bg-blue-500/15 blur-3xl" />
          <div className="absolute bottom-[-6rem] right-[-4rem] h-96 w-96 rounded-full bg-indigo-500/15 blur-3xl" />
          <svg
            className="absolute inset-0 h-full w-full opacity-[0.07]"
            xmlns="http://www.w3.org/2000/svg"
          >
            <defs>
              <pattern id="bizflow-register-grid" width="40" height="40" patternUnits="userSpaceOnUse">
                <path d="M 40 0 L 0 0 0 40" fill="none" stroke="currentColor" strokeWidth="1" />
              </pattern>
            </defs>
            <rect width="100%" height="100%" fill="url(#bizflow-register-grid)" />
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
            Start Managing Your Business Smarter.
          </h1>
          <p className="mt-4 text-sm sm:text-base text-slate-300 leading-relaxed">
            Create your BizFlow360 account to launch your organization workspace, coordinate teams,
            and oversee every branch from one secure platform.
          </p>

          <ul className="mt-8 space-y-4">
            {onboardingHighlights.map(({ icon: Icon, text }) => (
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

      {/* Right Registration Panel (~52% on desktop) */}
      <main className="lg:w-[52%] w-full flex-1 flex flex-col items-center justify-center px-4 py-10 sm:px-8 lg:px-14">
        <div className="w-full max-w-md">
          <div className="bg-white dark:bg-slate-900 rounded-2xl border border-slate-200/90 dark:border-slate-800 shadow-xl shadow-slate-200/60 dark:shadow-none p-7 sm:p-10">
            {isSuccess ? (
              <div className="text-center py-4 space-y-5">
                <div className="w-12 h-12 rounded-full bg-emerald-100 dark:bg-emerald-950/60 text-emerald-600 dark:text-emerald-400 flex items-center justify-center mx-auto">
                  <CheckCircle className="w-6 h-6" />
                </div>
                <div>
                  <h2 className="text-xl font-bold text-slate-900 dark:text-slate-100">
                    Account Created Successfully!
                  </h2>
                  <p className="text-sm text-slate-500 dark:text-slate-400 mt-2 leading-relaxed">
                    Your profile has been created for <span className="font-medium text-slate-700 dark:text-slate-200">{email.trim()}</span>.
                    Sign in to set up or select your organization workspace.
                  </p>
                </div>
                <Button
                  variant="primary"
                  fullWidth
                  size="lg"
                  onClick={() => navigate('/login')}
                >
                  Go to Sign In
                </Button>
              </div>
            ) : (
              <>
                <div className="mb-7">
                  <h2 className="text-2xl font-bold tracking-tight text-slate-900 dark:text-slate-100">
                    Create your account
                  </h2>
                  <p className="mt-1.5 text-sm text-slate-500 dark:text-slate-400">
                    Get started with your BizFlow360 workspace.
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

                <form className="space-y-4" onSubmit={handleSubmit} noValidate>
                  <div className="grid grid-cols-1 sm:grid-cols-2 gap-3.5">
                    <Input
                      label="First Name"
                      placeholder="John"
                      autoComplete="given-name"
                      value={firstName}
                      onChange={(e) => setFirstName(e.target.value)}
                      leftIcon={<User className="w-4 h-4" />}
                      disabled={isSubmitting}
                      required
                    />

                    <Input
                      label="Last Name"
                      placeholder="Doe"
                      autoComplete="family-name"
                      value={lastName}
                      onChange={(e) => setLastName(e.target.value)}
                      disabled={isSubmitting}
                      required
                    />
                  </div>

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

                  <div className="rounded-lg bg-slate-100/80 dark:bg-slate-800/60 px-3 py-2 text-xs space-y-1">
                    <p className="font-medium text-slate-600 dark:text-slate-300">Password requirements:</p>
                    <ul className="grid grid-cols-2 gap-1 text-[11px]">
                      <li className={password.length >= 8 ? 'text-emerald-600 dark:text-emerald-400 font-medium' : 'text-slate-500'}>
                        {password.length >= 8 ? '✓' : '•'} Minimum 8 characters
                      </li>
                      <li className={/[A-Z]/.test(password) ? 'text-emerald-600 dark:text-emerald-400 font-medium' : 'text-slate-500'}>
                        {/[A-Z]/.test(password) ? '✓' : '•'} 1 uppercase letter (A-Z)
                      </li>
                      <li className={/[a-z]/.test(password) ? 'text-emerald-600 dark:text-emerald-400 font-medium' : 'text-slate-500'}>
                        {/[a-z]/.test(password) ? '✓' : '•'} 1 lowercase letter (a-z)
                      </li>
                      <li className={/[0-9]/.test(password) ? 'text-emerald-600 dark:text-emerald-400 font-medium' : 'text-slate-500'}>
                        {/[0-9]/.test(password) ? '✓' : '•'} 1 number (0-9)
                      </li>
                    </ul>
                  </div>

                  <Input
                    label="Password"
                    type={showPassword ? 'text' : 'password'}
                    autoComplete="new-password"
                    placeholder="Minimum 8 characters"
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

                  <div className="rounded-lg bg-slate-100/80 dark:bg-slate-800/60 px-3 py-2 text-xs space-y-1">
                    <p className="font-medium text-slate-600 dark:text-slate-300">Password requirements:</p>
                    <ul className="grid grid-cols-2 gap-1 text-[11px]">
                      <li className={password.length >= 8 ? 'text-emerald-600 dark:text-emerald-400 font-medium' : 'text-slate-500'}>
                        {password.length >= 8 ? '✓' : '•'} Minimum 8 characters
                      </li>
                      <li className={/[A-Z]/.test(password) ? 'text-emerald-600 dark:text-emerald-400 font-medium' : 'text-slate-500'}>
                        {/[A-Z]/.test(password) ? '✓' : '•'} 1 uppercase letter (A-Z)
                      </li>
                      <li className={/[a-z]/.test(password) ? 'text-emerald-600 dark:text-emerald-400 font-medium' : 'text-slate-500'}>
                        {/[a-z]/.test(password) ? '✓' : '•'} 1 lowercase letter (a-z)
                      </li>
                      <li className={/[0-9]/.test(password) ? 'text-emerald-600 dark:text-emerald-400 font-medium' : 'text-slate-500'}>
                        {/[0-9]/.test(password) ? '✓' : '•'} 1 number (0-9)
                      </li>
                    </ul>
                  </div>

                  <Input
                    label="Confirm Password"
                    type={showConfirmPassword ? 'text' : 'password'}
                    autoComplete="new-password"
                    placeholder="Re-enter password"
                    value={confirmPassword}
                    onChange={(e) => setConfirmPassword(e.target.value)}
                    leftIcon={<Lock className="w-4 h-4" />}
                    disabled={isSubmitting}
                    rightIcon={
                      <button
                        type="button"
                        className="cursor-pointer rounded p-0.5 text-slate-400 hover:text-slate-600 dark:hover:text-slate-200 focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-blue-500"
                        onClick={() => setShowConfirmPassword((prev) => !prev)}
                        aria-label={showConfirmPassword ? 'Hide password confirmation' : 'Show password confirmation'}
                        aria-pressed={showConfirmPassword}
                        disabled={isSubmitting}
                      >
                        {showConfirmPassword ? <EyeOff className="w-4 h-4" /> : <Eye className="w-4 h-4" />}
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
                    leftIcon={<UserPlus className="w-4 h-4" />}
                    className="mt-2"
                  >
                    Create Account
                  </Button>
                </form>

                <div className="mt-7 pt-6 border-t border-slate-100 dark:border-slate-800 text-center">
                  <p className="text-sm text-slate-500 dark:text-slate-400">
                    Already have an account?{' '}
                    <Link
                      to="/login"
                      className="font-semibold text-blue-600 dark:text-blue-400 hover:text-blue-700 dark:hover:text-blue-300 hover:underline rounded focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-blue-500 focus-visible:ring-offset-2 dark:focus-visible:ring-offset-slate-900"
                    >
                      Sign in
                    </Link>
                  </p>
                </div>
              </>
            )}
          </div>

          <div className="mt-6 flex lg:hidden items-center justify-center gap-1.5 text-xs text-slate-500 dark:text-slate-400">
            <ShieldCheck className="w-4 h-4 text-emerald-500 shrink-0" />
            <span>Zero-trust in-memory authentication &amp; multi-tenant isolation</span>
          </div>
        </div>
      </main>
    </div>
  );
};

export default RegisterPage;
