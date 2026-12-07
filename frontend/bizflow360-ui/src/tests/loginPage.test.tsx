import { describe, it, expect, beforeEach, vi } from 'vitest';
import { render, screen, fireEvent, waitFor } from '@testing-library/react';
import { MemoryRouter, Routes, Route } from 'react-router-dom';
import { ThemeProvider } from '../context/ThemeContext';
import { ToastProvider } from '../context/ToastContext';
import { AuthProvider } from '../context/AuthContext';
import { LoginPage } from '../pages/LoginPage';
import { authService } from '../api/services/authService';
import { tokenStorage } from '../api/apiClient';

const renderLogin = () => {
  return render(
    <ThemeProvider>
      <ToastProvider>
        <AuthProvider>
          <MemoryRouter initialEntries={['/login']}>
            <Routes>
              <Route path="/login" element={<LoginPage />} />
              <Route path="/register" element={<div>Register Page</div>} />
              <Route path="/" element={<div>Dashboard Page</div>} />
            </Routes>
          </MemoryRouter>
        </AuthProvider>
      </ToastProvider>
    </ThemeProvider>
  );
};

describe('LoginPage Redesign (Phase 8.1)', () => {
  beforeEach(() => {
    vi.restoreAllMocks();
    tokenStorage.clearTokens();
    localStorage.clear();
    sessionStorage.clear();
  });

  it('renders the enterprise branding panel, login card headings, feature highlights, and Create account link', () => {
    renderLogin();

    expect(screen.getByText('BizFlow360')).toBeInTheDocument();
    expect(screen.getByText('One Platform. Every Business.')).toBeInTheDocument();
    expect(screen.getByText('Manage your business operations.')).toBeInTheDocument();
    expect(screen.getByText('Track customers, teams and performance.')).toBeInTheDocument();
    expect(screen.getByText('Control multiple branches from one platform.')).toBeInTheDocument();

    expect(screen.getByText('Welcome back')).toBeInTheDocument();
    expect(screen.getByText('Sign in to continue to BizFlow360.')).toBeInTheDocument();
    expect(screen.getByRole('button', { name: /Sign In/i })).toBeInTheDocument();

    const createAccountLink = screen.getByRole('link', { name: /Create account/i });
    expect(createAccountLink).toHaveAttribute('href', '/register');
  });

  it('toggles password visibility with accessible button state', () => {
    renderLogin();

    const passwordInput = screen.getByLabelText(/^Password/i) as HTMLInputElement;
    expect(passwordInput.type).toBe('password');

    const toggleBtn = screen.getByRole('button', { name: /Show password/i });
    expect(toggleBtn).toHaveAttribute('aria-pressed', 'false');

    fireEvent.click(toggleBtn);

    expect(passwordInput.type).toBe('text');
    const hideBtn = screen.getByRole('button', { name: /Hide password/i });
    expect(hideBtn).toHaveAttribute('aria-pressed', 'true');
  });

  it('displays validation error on empty submit without calling API', async () => {
    const loginSpy = vi.spyOn(authService, 'login');
    renderLogin();

    fireEvent.click(screen.getByRole('button', { name: /Sign In/i }));

    await waitFor(() => {
      expect(screen.getByRole('alert')).toHaveTextContent('Please enter both email and password.');
    });
    expect(loginSpy).not.toHaveBeenCalled();
  });

  it('prevents duplicate submissions while login is in flight and never persists tokens to Web Storage', async () => {
    let resolveLogin!: (val: Awaited<ReturnType<typeof authService.login>>) => void;
    const loginSpy = vi.spyOn(authService, 'login').mockImplementation(
      () =>
        new Promise((resolve) => {
          resolveLogin = resolve;
        })
    );

    renderLogin();

    fireEvent.change(screen.getByLabelText(/Email Address/i), {
      target: { value: 'user@bizflow360.com' },
    });
    fireEvent.change(screen.getByLabelText(/^Password/i), {
      target: { value: 'ValidPassword123!' },
    });

    const submitBtn = screen.getByRole('button', { name: /Sign In/i });
    fireEvent.click(submitBtn);
    fireEvent.click(submitBtn);

    expect(loginSpy).toHaveBeenCalledTimes(1);
    expect(submitBtn).toBeDisabled();

    resolveLogin({
      success: true,
      data: {
        requiresOrganizationSelection: false,
        accessToken: 'scoped-access',
        refreshToken: 'scoped-refresh',
        accessTokenExpiresAtUtc: '2026-12-03T18:00:00Z',
        refreshTokenExpiresAtUtc: '2026-12-10T18:00:00Z',
        user: { id: 'u1', email: 'user@bizflow360.com', fullName: 'Test User', isPlatformAdmin: false },
        activeOrganization: { id: 'org1', name: 'Alpha', slug: 'alpha', role: 'Owner' },
        availableOrganizations: [{ organizationId: 'org1', organizationName: 'Alpha', organizationSlug: 'alpha', role: 'Owner' }],
      },
      message: 'OK',
      errors: null,
    });

    await waitFor(() => {
      expect(screen.getByText('Dashboard Page')).toBeInTheDocument();
    });

    expect(tokenStorage.getAccessToken()).toBe('scoped-access');
    expect(localStorage.length).toBe(0);
    expect(sessionStorage.length).toBe(0);
  });
});
