import { describe, it, expect, beforeEach, vi } from 'vitest';
import { render, screen, fireEvent, waitFor, within } from '@testing-library/react';
import { MemoryRouter, Routes, Route, useNavigate } from 'react-router-dom';
import { ThemeProvider } from '../context/ThemeContext';
import { ToastProvider } from '../context/ToastContext';
import { AuthProvider, useAuth } from '../context/AuthContext';
import { ProtectedRoute } from '../components/auth/ProtectedRoute';
import { AppLayout } from '../layout/AppLayout';
import { DashboardPage } from '../pages/DashboardPage';
import { authService } from '../api/services/authService';
import { tokenStorage } from '../api/apiClient';

const renderWithProviders = (ui: React.ReactElement, initialEntries = ['/']) => {
  return render(
    <ThemeProvider>
      <ToastProvider>
        <AuthProvider>
          <MemoryRouter initialEntries={initialEntries}>{ui}</MemoryRouter>
        </AuthProvider>
      </ToastProvider>
    </ThemeProvider>
  );
};

const setupAuthenticatedSession = () => {
  vi.spyOn(authService, 'login').mockResolvedValueOnce({
    success: true,
    data: {
      requiresOrganizationSelection: false,
      accessToken: 'scoped-jwt-dashboard',
      refreshToken: 'scoped-refresh-dashboard',
      accessTokenExpiresAtUtc: '2026-12-03T18:00:00Z',
      refreshTokenExpiresAtUtc: '2026-12-10T18:00:00Z',
      user: {
        id: 'u-dash-1',
        email: 'jordan@bizflow-e2e.test',
        fullName: 'Jordan Single',
        isPlatformAdmin: false,
      },
      activeOrganization: {
        id: 'org-alpha',
        name: 'E2E Alpha Motors',
        slug: 'e2e-alpha-motors',
        role: 'Owner',
      },
      availableOrganizations: [
        {
          organizationId: 'org-alpha',
          organizationName: 'E2E Alpha Motors',
          organizationSlug: 'e2e-alpha-motors',
          role: 'Owner',
        },
      ],
    },
    message: 'OK',
    errors: null,
  });
};

describe('Dashboard & Layout Redesign (Phase 8.5)', () => {
  beforeEach(() => {
    vi.restoreAllMocks();
    tokenStorage.clearTokens();
    localStorage.clear();
    sessionStorage.clear();
  });

  it('renders welcome greeting with authenticated user name, organization, demo metric labels, and sample activity', async () => {
    setupAuthenticatedSession();

    const LoginTrigger = () => {
      const { login } = useAuth();
      const navigate = useNavigate();
      return (
        <button
          onClick={async () => {
            await login({ email: 'jordan@bizflow-e2e.test', password: 'Password123!' });
            navigate('/');
          }}
        >
          Sign In Test
        </button>
      );
    };

    const Harness = () => (
      <Routes>
        <Route path="/login" element={<LoginTrigger />} />
        <Route element={<ProtectedRoute />}>
          <Route path="/" element={<AppLayout />}>
            <Route index element={<DashboardPage />} />
          </Route>
        </Route>
      </Routes>
    );

    renderWithProviders(<Harness />);
    fireEvent.click(screen.getByText('Sign In Test'));

    await waitFor(() => {
      expect(screen.getByText(/Welcome back, Jordan Single/i)).toBeInTheDocument();
    });

    // Organization displayed in welcome header and top navbar
    expect(screen.getAllByText('E2E Alpha Motors').length).toBeGreaterThanOrEqual(2);

    // 4 KPI summary cards
    expect(screen.getByText('Total Customers')).toBeInTheDocument();
    expect(screen.getByText('Active Jobs')).toBeInTheDocument();
    expect(screen.getByText('Monthly Revenue')).toBeInTheDocument();
    expect(screen.getByText('Pending Payments')).toBeInTheDocument();

    // Clearly labelled as demo / sample data
    expect(screen.getByText(/Demo Metrics:/i)).toBeInTheDocument();
    expect(screen.getAllByText('Sample Data').length).toBeGreaterThanOrEqual(4);

    // Sample Recent Activity
    expect(screen.getByText('Recent Activity')).toBeInTheDocument();
    expect(screen.getByText('Sample Job Card #1042 Updated')).toBeInTheDocument();
  });

  it('renders empty state when no recent activity is available', () => {
    renderWithProviders(<DashboardPage sampleActivities={[]} />);

    expect(screen.getByText('No recent activity yet')).toBeInTheDocument();
    expect(screen.getByText(/Live operational events will appear here/i)).toBeInTheDocument();
  });

  it('renders sidebar links, Coming Soon modules, mobile nav drawer, user dropdown, and executes AuthContext logout', async () => {
    setupAuthenticatedSession();
    const logoutSpy = vi.spyOn(authService, 'logout').mockResolvedValueOnce({
      success: true,
      data: { isSuccess: true, message: 'Revoked' },
      message: 'Revoked',
      errors: null,
    });

    const LoginTrigger = () => {
      const { login } = useAuth();
      const navigate = useNavigate();
      return (
        <div>
          <div>Login Screen</div>
          <button
            onClick={async () => {
              await login({ email: 'jordan@bizflow-e2e.test', password: 'Password123!' });
              navigate('/');
            }}
          >
            Sign In Test
          </button>
        </div>
      );
    };

    const Harness = () => (
      <Routes>
        <Route path="/login" element={<LoginTrigger />} />
        <Route element={<ProtectedRoute />}>
          <Route path="/" element={<AppLayout />}>
            <Route index element={<DashboardPage />} />
          </Route>
        </Route>
      </Routes>
    );

    renderWithProviders(<Harness />);
    fireEvent.click(screen.getByText('Sign In Test'));

    await waitFor(() => {
      expect(screen.getByText(/Welcome back, Jordan Single/i)).toBeInTheDocument();
    });

    // Sidebar navigation & Coming Soon modules
    const sidebar = within(screen.getByRole('complementary', { name: /Primary sidebar/i }));
    expect(sidebar.getByText('Garage Management')).toBeInTheDocument();
    expect(sidebar.getByText('Inventory')).toBeInTheDocument();
    expect(sidebar.getByText('Customers')).toBeInTheDocument();
    expect(sidebar.getByText('Reports')).toBeInTheDocument();
    expect(sidebar.getAllByText('Coming Soon').length).toBe(2);

    // Open mobile navigation drawer
    fireEvent.click(screen.getByRole('button', { name: /Open mobile menu/i }));
    expect(screen.getByRole('dialog', { name: /Mobile navigation/i })).toBeInTheDocument();
    fireEvent.click(screen.getByRole('button', { name: /Close navigation drawer/i }));
    expect(screen.queryByRole('dialog', { name: /Mobile navigation/i })).not.toBeInTheDocument();

    // Open user profile dropdown and sign out
    fireEvent.click(screen.getByRole('button', { name: /User menu/i }));
    expect(screen.getByText('jordan@bizflow-e2e.test')).toBeInTheDocument();

    fireEvent.click(screen.getByRole('button', { name: /Sign Out/i }));

    await waitFor(() => {
      expect(logoutSpy).toHaveBeenCalledWith({ refreshToken: 'scoped-refresh-dashboard' });
      expect(screen.getByText('Login Screen')).toBeInTheDocument();
    });

    expect(tokenStorage.getAccessToken()).toBeNull();
    expect(tokenStorage.getRefreshToken()).toBeNull();
    expect(localStorage.length).toBe(0);
    expect(sessionStorage.length).toBe(0);
  });

  it('enforces ProtectedRoute by redirecting unauthenticated users to /login', async () => {
    renderWithProviders(
      <Routes>
        <Route path="/login" element={<div>Login Guarded</div>} />
        <Route element={<ProtectedRoute />}>
          <Route path="/" element={<AppLayout />}>
            <Route index element={<DashboardPage />} />
          </Route>
        </Route>
      </Routes>
    );

    await waitFor(() => {
      expect(screen.getByText('Login Guarded')).toBeInTheDocument();
    });
  });
});
