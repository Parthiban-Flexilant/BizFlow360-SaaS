import { describe, it, expect, beforeEach, vi } from 'vitest';
import { render, screen, fireEvent, waitFor } from '@testing-library/react';
import { MemoryRouter, Routes, Route, useNavigate } from 'react-router-dom';
import { ThemeProvider } from '../context/ThemeContext';
import { ToastProvider } from '../context/ToastContext';
import { AuthProvider, useAuth } from '../context/AuthContext';
import { SettingsPage } from '../pages/SettingsPage';
import { UserProfileDropdown } from '../layout/UserProfileDropdown';
import { authService } from '../api/services/authService';
import { tokenStorage } from '../api/apiClient';

const renderWithProviders = (ui: React.ReactElement, initialEntries = ['/settings']) => {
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

const mockLogin = () => {
  vi.spyOn(authService, 'login').mockResolvedValueOnce({
    success: true,
    data: {
      requiresOrganizationSelection: false,
      accessToken: 'secret-jwt-token-do-not-render',
      refreshToken: 'secret-refresh-token-do-not-render',
      accessTokenExpiresAtUtc: '2026-12-03T18:00:00Z',
      refreshTokenExpiresAtUtc: '2026-12-10T18:00:00Z',
      user: {
        id: 'u-settings-1',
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

describe('SettingsPage & UserProfileDropdown Redesign (Phase 8.7)', () => {
  beforeEach(() => {
    vi.restoreAllMocks();
    tokenStorage.clearTokens();
    localStorage.clear();
    sessionStorage.clear();
  });

  it('renders authenticated user profile, active workspace info, theme toggle, and excludes unsupported settings or tokens', async () => {
    mockLogin();

    const Harness = () => {
      const { login, isAuthenticated } = useAuth();
      return (
        <>
          {!isAuthenticated && (
            <button onClick={() => login({ email: 'jordan@bizflow-e2e.test', password: 'Password123!' })}>
              Sign In
            </button>
          )}
          <SettingsPage />
        </>
      );
    };

    const { container } = renderWithProviders(<Harness />);
    fireEvent.click(screen.getByText('Sign In'));

    await waitFor(() => {
      expect(screen.getByText('Jordan Single')).toBeInTheDocument();
    });

    // Account Profile
    expect(screen.getByText('jordan@bizflow-e2e.test')).toBeInTheDocument();

    // Workspace Information
    expect(screen.getByText('E2E Alpha Motors')).toBeInTheDocument();
    expect(screen.getByText('/e2e-alpha-motors')).toBeInTheDocument();
    expect(screen.getAllByText('Owner').length).toBeGreaterThanOrEqual(1);

    // Supported Change Password is now wired; unsupported settings must NOT be rendered
    expect(screen.getByText(/Change Password/i)).toBeInTheDocument();
    expect(screen.queryByText(/Two-Factor|MFA/i)).not.toBeInTheDocument();
    expect(screen.queryByRole('button', { name: /Save Preferences/i })).not.toBeInTheDocument();

    // Theme toggle works cleanly
    const darkBtn = screen.getByRole('button', { name: /Dark Theme/i });
    fireEvent.click(darkBtn);
    expect(darkBtn).toHaveAttribute('aria-pressed', 'true');
    expect(screen.getByText(/^dark$/i)).toBeInTheDocument();

    // No raw JWT or refresh tokens exposed in DOM or Web Storage
    expect(container.textContent).not.toContain('secret-jwt-token-do-not-render');
    expect(container.textContent).not.toContain('secret-refresh-token-do-not-render');
    expect(sessionStorage.length).toBe(0);
    expect(localStorage.getItem('accessToken')).toBeNull();
    expect(localStorage.getItem('refreshToken')).toBeNull();
  });

  it('UserProfileDropdown navigates to /settings and /profile, closes on Escape, and executes logout', async () => {
    mockLogin();
    const logoutSpy = vi.spyOn(authService, 'logout').mockResolvedValueOnce({
      success: true,
      data: { isSuccess: true, message: 'Revoked' },
      message: 'Revoked',
      errors: null,
    });

    const HeaderHarness = () => {
      const { login, isAuthenticated } = useAuth();
      const navigate = useNavigate();
      return (
        <div>
          {!isAuthenticated && (
            <button
              onClick={async () => {
                await login({ email: 'jordan@bizflow-e2e.test', password: 'Password123!' });
                navigate('/settings');
              }}
            >
              Sign In
            </button>
          )}
          <UserProfileDropdown />
          <Routes>
            <Route path="/settings" element={<div>Settings View</div>} />
            <Route path="/profile" element={<div>Profile View</div>} />
            <Route path="/login" element={<div>Login View</div>} />
          </Routes>
        </div>
      );
    };

    renderWithProviders(<HeaderHarness />);
    fireEvent.click(screen.getByText('Sign In'));

    await waitFor(() => expect(screen.getByText('Settings View')).toBeInTheDocument());

    const menuTrigger = screen.getByRole('button', { name: /User menu/i });
    fireEvent.click(menuTrigger);
    expect(menuTrigger).toHaveAttribute('aria-expanded', 'true');

    // Escape closes dropdown
    fireEvent.keyDown(document, { key: 'Escape' });
    expect(menuTrigger).toHaveAttribute('aria-expanded', 'false');

    // Navigate to /profile
    fireEvent.click(menuTrigger);
    fireEvent.click(screen.getByRole('button', { name: /User Profile/i }));
    await waitFor(() => expect(screen.getByText('Profile View')).toBeInTheDocument());

    // Sign out
    fireEvent.click(menuTrigger);
    fireEvent.click(screen.getByRole('button', { name: /Sign Out/i }));

    await waitFor(() => {
      expect(logoutSpy).toHaveBeenCalledWith({
        refreshToken: 'secret-refresh-token-do-not-render',
      });
      expect(screen.getByText('Login View')).toBeInTheDocument();
    });

    expect(tokenStorage.getAccessToken()).toBeNull();
    expect(tokenStorage.getRefreshToken()).toBeNull();
  });
});
