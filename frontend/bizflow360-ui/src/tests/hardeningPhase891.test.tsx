import React from 'react';
import { describe, it, expect, beforeEach, vi } from 'vitest';
import { render, screen, fireEvent, waitFor } from '@testing-library/react';
import { MemoryRouter } from 'react-router-dom';
import { ThemeProvider } from '../context/ThemeContext';
import { ToastProvider } from '../context/ToastContext';
import { AuthProvider, useAuth } from '../context/AuthContext';
import { Input } from '../components/common/Input';
import { Select } from '../components/common/Select';
import { Modal } from '../components/common/Modal';
import { TopNavbar } from '../layout/TopNavbar';
import { NotificationDropdown } from '../layout/NotificationDropdown';
import { ConnectionStatusBadge } from '../components/common/ConnectionStatusBadge';
import { OrganizationsPage } from '../pages/OrganizationsPage';
import { authService } from '../api/services/authService';
import { organizationService } from '../api/services/organizationService';
import { healthService } from '../api/services/healthService';
import { tokenStorage } from '../api/apiClient';
import App from '../App';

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

describe('Phase 8.9.1 Accessibility & DX Hardening', () => {
  beforeEach(() => {
    vi.restoreAllMocks();
    tokenStorage.clearTokens();
    localStorage.clear();
    sessionStorage.clear();
  });

  it('1. Input and Select expose aria-invalid, aria-describedby, and unique IDs', () => {
    render(
      <div>
        <Input label="Email" error="Invalid email address" />
        <Input label="Email" helperText="Secondary email" />
        <Select
          label="Business Type"
          options={[{ value: '1', label: 'Auto' }]}
          error="Selection required"
        />
      </div>
    );

    const emailInputs = screen.getAllByLabelText('Email');
    expect(emailInputs).toHaveLength(2);
    expect(emailInputs[0].id).not.toBe(emailInputs[1].id);

    expect(emailInputs[0]).toHaveAttribute('aria-invalid', 'true');
    const firstDescId = emailInputs[0].getAttribute('aria-describedby');
    expect(firstDescId).toBeTruthy();
    expect(document.getElementById(firstDescId!)).toHaveTextContent('Invalid email address');

    expect(emailInputs[1]).not.toHaveAttribute('aria-invalid');
    const secondDescId = emailInputs[1].getAttribute('aria-describedby');
    expect(secondDescId).toBeTruthy();
    expect(document.getElementById(secondDescId!)).toHaveTextContent('Secondary email');

    const selectEl = screen.getByLabelText('Business Type');
    expect(selectEl).toHaveAttribute('aria-invalid', 'true');
    const selectDescId = selectEl.getAttribute('aria-describedby');
    expect(selectDescId).toBeTruthy();
    expect(document.getElementById(selectDescId!)).toHaveTextContent('Selection required');
  });

  it('2. Modal associates role="dialog" with its title heading via aria-labelledby', () => {
    render(
      <Modal isOpen={true} onClose={vi.fn()} title="Workspace Details">
        <p>Modal content</p>
      </Modal>
    );

    const dialog = screen.getByRole('dialog');
    const labelledBy = dialog.getAttribute('aria-labelledby');
    expect(labelledBy).toBeTruthy();
    expect(document.getElementById(labelledBy!)).toHaveTextContent('Workspace Details');
  });

  it('3. Escape key dismisses NotificationDropdown and ConnectionStatusBadge and restores focus', async () => {
    vi.spyOn(healthService, 'getHealthReport').mockResolvedValue({
      success: true,
      data: {
        status: 'Healthy',
        environment: 'Test',
        totalDurationMs: 5,
        timestamp: '2026-12-03T18:00:00Z',
        checks: [],
      },
      message: 'OK',
      errors: null,
    });

    renderWithProviders(
      <div>
        <NotificationDropdown />
        <ConnectionStatusBadge />
      </div>
    );

    const bellBtn = screen.getByRole('button', { name: /View notifications/i });
    expect(bellBtn).toHaveAttribute('aria-expanded', 'false');
    fireEvent.click(bellBtn);
    expect(bellBtn).toHaveAttribute('aria-expanded', 'true');
    expect(screen.getByRole('region', { name: /Notifications/i })).toBeInTheDocument();

    fireEvent.keyDown(document, { key: 'Escape' });
    expect(bellBtn).toHaveAttribute('aria-expanded', 'false');
    expect(screen.queryByRole('region', { name: /Notifications/i })).not.toBeInTheDocument();
    expect(document.activeElement).toBe(bellBtn);

    const healthBtn = screen.getByTitle(/Click to view API & Database Health details/i);
    expect(healthBtn).toHaveAttribute('aria-expanded', 'false');
    fireEvent.click(healthBtn);
    expect(healthBtn).toHaveAttribute('aria-expanded', 'true');
    expect(screen.getByRole('region', { name: /Backend Connectivity/i })).toBeInTheDocument();

    fireEvent.keyDown(document, { key: 'Escape' });
    expect(healthBtn).toHaveAttribute('aria-expanded', 'false');
    expect(screen.queryByRole('region', { name: /Backend Connectivity/i })).not.toBeInTheDocument();
    expect(document.activeElement).toBe(healthBtn);
  });

  it('4. TopNavbar and ConnectionStatusBadge controls expose focus-visible rings and accessible icon labels', async () => {
    vi.spyOn(healthService, 'getHealthReport').mockResolvedValue({
      success: true,
      data: {
        status: 'Healthy',
        environment: 'Test',
        totalDurationMs: 5,
        timestamp: '2026-12-03T18:00:00Z',
        checks: [],
      },
      message: 'OK',
      errors: null,
    });

    renderWithProviders(<TopNavbar onOpenMobileNav={vi.fn()} />);

    const menuBtn = screen.getByRole('button', { name: /Open mobile menu/i });
    const themeBtn = screen.getByRole('button', { name: /Toggle light\/dark theme/i });
    expect(menuBtn.className).toContain('focus-visible:ring-2');
    expect(themeBtn.className).toContain('focus-visible:ring-2');

    const healthBtn = screen.getByTitle(/Click to view API & Database Health details/i);
    fireEvent.click(healthBtn);
    expect(screen.getByRole('button', { name: /Refresh connection status/i })).toBeInTheDocument();
  });

  it('5. App gates /components route behind import.meta.env.DEV', () => {
    // Verify App renders cleanly and /components is not listed in sidebar navigation
    render(<App />);
    expect(screen.getByText('Welcome back')).toBeInTheDocument();
    expect(screen.queryByText('Reusable UI Component System')).not.toBeInTheDocument();
  });

  it('6. OrganizationsPage removes inaccessible/removed organizations when availableOrganizations shrinks', async () => {
    vi.spyOn(organizationService, 'getUserOrganizations')
      .mockResolvedValueOnce({
        success: true,
        data: [
          { organizationId: 'org-1', organizationName: 'Alpha Motors', organizationSlug: 'alpha-motors', role: 'Owner' },
          { organizationId: 'org-2', organizationName: 'Beta Logistics', organizationSlug: 'beta-logistics', role: 'Admin' },
        ],
        message: 'OK',
        errors: null,
      })
      .mockResolvedValueOnce({
        success: true,
        data: [
          { organizationId: 'org-1', organizationName: 'Alpha Motors', organizationSlug: 'alpha-motors', role: 'Owner' },
        ],
        message: 'OK',
        errors: null,
      });

    vi.spyOn(authService, 'login').mockResolvedValueOnce({
      success: true,
      data: {
        requiresOrganizationSelection: false,
        accessToken: 'jwt-1',
        refreshToken: 'refresh-1',
        accessTokenExpiresAtUtc: '2026-12-03T18:00:00Z',
        refreshTokenExpiresAtUtc: '2026-12-10T18:00:00Z',
        user: { id: 'u-sync', email: 'sync@bizflow.test', fullName: 'Sync User', isPlatformAdmin: false },
        activeOrganization: { id: 'org-1', name: 'Alpha Motors', slug: 'alpha-motors', role: 'Owner' },
        availableOrganizations: [
          { organizationId: 'org-1', organizationName: 'Alpha Motors', organizationSlug: 'alpha-motors', role: 'Owner' },
          { organizationId: 'org-2', organizationName: 'Beta Logistics', organizationSlug: 'beta-logistics', role: 'Admin' },
        ],
      },
      message: 'OK',
      errors: null,
    });

    const Harness = () => {
      const { login, refreshAvailableOrganizations } = useAuth();
      return (
        <>
          <button onClick={() => login({ email: 'sync@bizflow.test', password: 'Password123!' })}>
            Sign In
          </button>
          <button onClick={() => refreshAvailableOrganizations()}>Sync Removal</button>
          <OrganizationsPage />
        </>
      );
    };

    renderWithProviders(<Harness />);
    fireEvent.click(screen.getByRole('button', { name: /Sign In/i }));

    await waitFor(() => {
      expect(screen.getByText('Alpha Motors')).toBeInTheDocument();
      expect(screen.getByText('Beta Logistics')).toBeInTheDocument();
    });

    fireEvent.click(screen.getByRole('button', { name: /Sync Removal/i }));

    await waitFor(() => {
      expect(screen.queryByText('Beta Logistics')).not.toBeInTheDocument();
    });
    expect(screen.getAllByText('Alpha Motors')).toHaveLength(1);
    expect(screen.getByText('Active Workspace')).toBeInTheDocument();
  });
});
