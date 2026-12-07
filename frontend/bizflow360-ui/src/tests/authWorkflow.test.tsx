import React from 'react';
import { describe, it, expect, beforeEach, vi } from 'vitest';
import { render, screen, fireEvent, waitFor } from '@testing-library/react';
import { MemoryRouter, Routes, Route } from 'react-router-dom';
import { AuthProvider, useAuth } from '../context/AuthContext';
import { ToastProvider } from '../context/ToastContext';
import { ThemeProvider } from '../context/ThemeContext';
import { LoginPage } from '../pages/LoginPage';
import { ProtectedRoute } from '../components/auth/ProtectedRoute';
import { tokenStorage } from '../api/apiClient';
import { authService } from '../api/services/authService';

const renderWithProviders = (ui: React.ReactElement, { initialEntries = ['/login'] } = {}) => {
  return render(
    <ThemeProvider>
      <ToastProvider>
        <AuthProvider>
          <MemoryRouter initialEntries={initialEntries}>
            {ui}
          </MemoryRouter>
        </AuthProvider>
      </ToastProvider>
    </ThemeProvider>
  );
};

describe('Auth Workflow & Route Protection Integration', () => {
  beforeEach(() => {
    vi.restoreAllMocks();
    tokenStorage.clearTokens();
    localStorage.clear();
    sessionStorage.clear();
  });

  it('Scenario 11: Public route renders without authentication', () => {
    renderWithProviders(<LoginPage />);

    expect(screen.getByText('Welcome back')).toBeInTheDocument();
    expect(screen.getByLabelText(/Email Address/i)).toBeInTheDocument();
    expect(screen.getByLabelText(/^Password/i)).toBeInTheDocument();
  });

  it('Scenario 8: Failed login shows appropriate error message', async () => {
    vi.spyOn(authService, 'login').mockRejectedValueOnce(
      new Error('Invalid email or password.')
    );

    renderWithProviders(<LoginPage />);

    fireEvent.change(screen.getByLabelText(/Email Address/i), {
      target: { value: 'wrong@example.com' },
    });
    fireEvent.change(screen.getByLabelText(/^Password/i), {
      target: { value: 'WrongPassword123' },
    });

    fireEvent.click(screen.getByRole('button', { name: /Sign In/i }));

    await waitFor(() => {
      expect(screen.getByRole('alert')).toBeInTheDocument();
      expect(screen.getByText('Invalid email or password.')).toBeInTheDocument();
    });

    // Verify no tokens were stored
    expect(tokenStorage.getAccessToken()).toBeNull();
  });

  it('Scenario 1: Login with valid credentials and single organization sets scoped context', async () => {
    vi.spyOn(authService, 'login').mockResolvedValueOnce({
      success: true,
      data: {
        requiresOrganizationSelection: false,
        accessToken: 'scoped-access-jwt-token',
        refreshToken: 'scoped-refresh-token',
        accessTokenExpiresAtUtc: '2026-12-01T00:00:00Z',
        refreshTokenExpiresAtUtc: '2026-12-07T00:00:00Z',
        user: {
          id: 'user-001',
          email: 'admin@bizflow360.com',
          fullName: 'Parthiban Admin',
          isPlatformAdmin: false,
        },
        activeOrganization: {
          id: 'org-001',
          name: 'Apex Auto Services',
          slug: 'apex-auto',
          role: 'Owner',
        },
        availableOrganizations: [
          {
            organizationId: 'org-001',
            organizationName: 'Apex Auto Services',
            organizationSlug: 'apex-auto',
            role: 'Owner',
          },
        ],
      },
      message: 'Login successful.',
      errors: null,
      timestamp: '2026-11-30T12:00:00Z',
    });

    renderWithProviders(
      <Routes>
        <Route path="/login" element={<LoginPage />} />
        <Route path="/" element={<div data-testid="dashboard-view">Dashboard Content</div>} />
      </Routes>
    );

    fireEvent.change(screen.getByLabelText(/Email Address/i), {
      target: { value: 'admin@bizflow360.com' },
    });
    fireEvent.change(screen.getByLabelText(/^Password/i), {
      target: { value: 'SecurePassword123!' },
    });

    fireEvent.click(screen.getByRole('button', { name: /Sign In/i }));

    await waitFor(() => {
      expect(tokenStorage.getAccessToken()).toBe('scoped-access-jwt-token');
      expect(tokenStorage.getRefreshToken()).toBe('scoped-refresh-token');
      expect(tokenStorage.getActiveOrganizationId()).toBe('org-001');
      expect(screen.getByTestId('dashboard-view')).toBeInTheDocument();
    });
  });

  it('Scenario 2: Login with valid credentials and multiple organizations sets requiresOrganizationSelection = true', async () => {
    vi.spyOn(authService, 'login').mockResolvedValueOnce({
      success: true,
      data: {
        requiresOrganizationSelection: true,
        accessToken: 'unscoped-access-jwt',
        refreshToken: 'unscoped-refresh-token',
        accessTokenExpiresAtUtc: '2026-12-01T00:00:00Z',
        refreshTokenExpiresAtUtc: '2026-12-07T00:00:00Z',
        user: {
          id: 'user-002',
          email: 'multi@bizflow360.com',
          fullName: 'Multi Org User',
          isPlatformAdmin: false,
        },
        activeOrganization: null,
        availableOrganizations: [
          {
            organizationId: 'org-101',
            organizationName: 'First Logistics',
            organizationSlug: 'first-logistics',
            role: 'Owner',
          },
          {
            organizationId: 'org-102',
            organizationName: 'Second Warehouse',
            organizationSlug: 'second-warehouse',
            role: 'Manager',
          },
        ],
      },
      message: 'Organization selection required.',
      errors: null,
      timestamp: '2026-11-30T12:00:00Z',
    });

    renderWithProviders(<LoginPage />);

    fireEvent.change(screen.getByLabelText(/Email Address/i), {
      target: { value: 'multi@bizflow360.com' },
    });
    fireEvent.change(screen.getByLabelText(/^Password/i), {
      target: { value: 'ValidPassword123!' },
    });

    fireEvent.click(screen.getByRole('button', { name: /Sign In/i }));

    await waitFor(() => {
      // Unscoped tokens stored in memory
      expect(tokenStorage.getAccessToken()).toBe('unscoped-access-jwt');
      // Modal opened
      expect(screen.getByText('Choose Your Workspace')).toBeInTheDocument();
      expect(screen.getByText('First Logistics')).toBeInTheDocument();
      expect(screen.getByText('Second Warehouse')).toBeInTheDocument();
    });
  });

  it('Scenario 3: Login with zero organizations prompts for onboarding', async () => {
    vi.spyOn(authService, 'login').mockResolvedValueOnce({
      success: true,
      data: {
        requiresOrganizationSelection: false,
        accessToken: 'unscoped-access-jwt-0',
        refreshToken: 'unscoped-refresh-0',
        accessTokenExpiresAtUtc: '2026-12-01T00:00:00Z',
        refreshTokenExpiresAtUtc: '2026-12-07T00:00:00Z',
        user: {
          id: 'user-003',
          email: 'zero@bizflow360.com',
          fullName: 'New Org Owner',
          isPlatformAdmin: false,
        },
        activeOrganization: null,
        availableOrganizations: [],
      },
      message: 'No organizations found.',
      errors: null,
      timestamp: '2026-11-30T12:00:00Z',
    });

    renderWithProviders(<LoginPage />);

    fireEvent.change(screen.getByLabelText(/Email Address/i), {
      target: { value: 'zero@bizflow360.com' },
    });
    fireEvent.change(screen.getByLabelText(/^Password/i), {
      target: { value: 'ValidPassword123!' },
    });

    fireEvent.click(screen.getByRole('button', { name: /Sign In/i }));

    await waitFor(() => {
      expect(screen.getByText('Create Your Workspace')).toBeInTheDocument();
      expect(screen.getByLabelText(/Organization Name/i)).toBeInTheDocument();
    });
  });

  it('Scenario 4: Organization selection updates active organization and token', async () => {
    const TestComponent = () => {
      const { selectOrganization, activeOrganization } = useAuth();
      return (
        <div>
          <span data-testid="active-org">{activeOrganization?.name || 'None'}</span>
          <button
            onClick={() => selectOrganization('org-target-99')}
          >
            Select Target
          </button>
        </div>
      );
    };

    tokenStorage.setTokens({
      accessToken: 'initial-unscoped-token',
      refreshToken: 'initial-unscoped-refresh',
      activeOrganizationId: null,
    });

    const selectSpy = vi.spyOn(authService, 'selectOrganization').mockResolvedValueOnce({
      success: true,
      data: {
        accessToken: 'target-scoped-token-99',
        refreshToken: 'target-scoped-refresh-99',
        accessTokenExpiresAtUtc: '2026-12-01T00:00:00Z',
        refreshTokenExpiresAtUtc: '2026-12-07T00:00:00Z',
        user: {
          id: 'user-002',
          email: 'user@bizflow360.com',
          fullName: 'Test User',
          isPlatformAdmin: false,
        },
        selectedOrganization: {
          id: 'org-target-99',
          name: 'Target Scoped Org',
          slug: 'target-scoped',
          role: 'Admin',
        },
      },
      message: 'Selected',
      errors: null,
    });

    renderWithProviders(<TestComponent />, { initialEntries: ['/'] });

    fireEvent.click(screen.getByText('Select Target'));

    await waitFor(() => {
      expect(selectSpy).toHaveBeenCalledWith({
        organizationId: 'org-target-99',
        currentRefreshToken: 'initial-unscoped-refresh',
      });
      expect(tokenStorage.getAccessToken()).toBe('target-scoped-token-99');
      expect(tokenStorage.getActiveOrganizationId()).toBe('org-target-99');
      expect(screen.getByTestId('active-org')).toHaveTextContent('Target Scoped Org');
    });
  });

  it('Scenario 9: Logout clears tokens and resets auth state', async () => {
    const logoutSpy = vi.spyOn(authService, 'logout').mockResolvedValueOnce({
      success: true,
      data: { isSuccess: true, message: 'Revoked' },
      message: 'Logged out',
      errors: null,
    });

    const TestComponent = () => {
      const { logout, isAuthenticated } = useAuth();
      return (
        <div>
          <span data-testid="auth-status">{isAuthenticated ? 'logged-in' : 'logged-out'}</span>
          <button onClick={() => logout()}>Perform Logout</button>
        </div>
      );
    };

    tokenStorage.setTokens({
      accessToken: 'active-token',
      refreshToken: 'active-refresh',
      activeOrganizationId: 'org-1',
    });

    renderWithProviders(<TestComponent />);

    fireEvent.click(screen.getByText('Perform Logout'));

    await waitFor(() => {
      expect(logoutSpy).toHaveBeenCalledWith({ refreshToken: 'active-refresh' });
      expect(tokenStorage.getAccessToken()).toBeNull();
      expect(tokenStorage.getRefreshToken()).toBeNull();
      expect(tokenStorage.getActiveOrganizationId()).toBeNull();
      expect(screen.getByTestId('auth-status')).toHaveTextContent('logged-out');
    });
  });

  it('Scenario 10: Protected route redirects unauthenticated user to login', () => {
    renderWithProviders(
      <Routes>
        <Route path="/login" element={<div data-testid="login-view">Login Form</div>} />
        <Route element={<ProtectedRoute />}>
          <Route path="/dashboard" element={<div data-testid="dashboard-view">Protected Dashboard</div>} />
        </Route>
      </Routes>,
      { initialEntries: ['/dashboard'] }
    );

    // Unauthenticated user attempting to access /dashboard must be redirected to /login
    expect(screen.getByTestId('login-view')).toBeInTheDocument();
    expect(screen.queryByTestId('dashboard-view')).not.toBeInTheDocument();
  });
});
