import React from 'react';
import { describe, it, expect, beforeEach, vi } from 'vitest';
import { render, screen, fireEvent, waitFor } from '@testing-library/react';
import { MemoryRouter } from 'react-router-dom';
import { AuthProvider } from '../context/AuthContext';
import { ToastProvider } from '../context/ToastContext';
import { ThemeProvider } from '../context/ThemeContext';
import { RegisterPage } from '../pages/RegisterPage';
import { OnboardOrganizationModal } from '../components/auth/OnboardOrganizationModal';
import { authService } from '../api/services/authService';
import { BusinessType } from '../api/types';

const renderWithProviders = (ui: React.ReactElement, { initialEntries = ['/'] } = {}) => {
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

describe('Frontend API Contract Alignment Tests (Phase 7.6)', () => {
  beforeEach(() => {
    vi.restoreAllMocks();
  });

  describe('Fix 1: Organization Onboarding Contract', () => {
    it('submits payload matching the exact backend OnboardOrganizationRequest DTO', async () => {
      let capturedPayload: any = null;
      vi.spyOn(authService, 'onboardOrganization').mockImplementation(async (payload) => {
        capturedPayload = payload;
        return {
          success: true,
          data: {
            organizationId: 'new-org-id',
            name: payload.name,
            slug: payload.slug,
            mainBranchId: 'main-branch-id',
            ownerMembershipId: 'owner-id',
          },
          message: 'Created',
          errors: null,
        };
      });

      // Mock selectOrganization which is called post-onboarding
      vi.spyOn(authService, 'selectOrganization').mockResolvedValueOnce({
        success: true,
        data: {
          accessToken: 'new-token',
          refreshToken: 'new-refresh',
          accessTokenExpiresAtUtc: '2026-12-01T00:00:00Z',
          refreshTokenExpiresAtUtc: '2026-12-07T00:00:00Z',
          user: { id: 'u1', email: 'u@test.com', fullName: 'User', isPlatformAdmin: false },
          selectedOrganization: { id: 'new-org-id', name: 'Apex Auto Repair', slug: 'apex-auto', role: 'Owner' },
        },
        message: 'Selected',
        errors: null,
      });

      renderWithProviders(<OnboardOrganizationModal isOpen={true} canDismiss={true} />);

      // Fill in Name and Slug
      fireEvent.change(screen.getByLabelText(/Organization Name/i), {
        target: { value: 'Apex Auto Repair' },
      });

      // Select BusinessType: Logistics & Fleet (7)
      fireEvent.change(screen.getByLabelText(/Business Type/i), {
        target: { value: String(BusinessType.Logistics) },
      });

      // Submit form
      fireEvent.click(screen.getByRole('button', { name: /Create Workspace/i }));

      await waitFor(() => {
        expect(capturedPayload).not.toBeNull();
      });

      // Verify payload matches backend DTO exactly
      expect(capturedPayload).toEqual({
        name: 'Apex Auto Repair',
        slug: 'apex-auto-repair',
        businessType: BusinessType.Logistics,
        currency: 'USD',
        timeZone: 'UTC',
      });

      // Verify mainBranchName and mainBranchCode are NOT sent to backend
      expect(capturedPayload.mainBranchName).toBeUndefined();
      expect(capturedPayload.mainBranchCode).toBeUndefined();
    });

    it('rejects invalid slug formats according to backend regex', async () => {
      const onboardSpy = vi.spyOn(authService, 'onboardOrganization');

      renderWithProviders(<OnboardOrganizationModal isOpen={true} canDismiss={true} />);

      fireEvent.change(screen.getByLabelText(/Organization Name/i), {
        target: { value: 'Test Org' },
      });

      // Manually enter invalid slug with spaces and special characters
      fireEvent.change(screen.getByLabelText(/Organization Slug/i), {
        target: { value: 'invalid slug!@#' },
      });

      fireEvent.click(screen.getByRole('button', { name: /Create Workspace/i }));

      await waitFor(() => {
        expect(screen.getByText(/Slug may only contain lowercase alphanumeric characters and hyphens/i)).toBeInTheDocument();
      });

      expect(onboardSpy).not.toHaveBeenCalled();
    });
  });

  describe('Fix 2: Registration Password Validation', () => {
    it('rejects a 7-character password with a clear validation error', async () => {
      const registerSpy = vi.spyOn(authService, 'register');

      renderWithProviders(<RegisterPage />);

      fireEvent.change(screen.getByLabelText(/First Name/i), { target: { value: 'John' } });
      fireEvent.change(screen.getByLabelText(/Last Name/i), { target: { value: 'Doe' } });
      fireEvent.change(screen.getByLabelText(/Email Address/i), { target: { value: 'john.doe@test.com' } });
      fireEvent.change(screen.getByLabelText(/^Password/i), { target: { value: 'Pass12!' } }); // 7 characters
      fireEvent.change(screen.getByLabelText(/Confirm Password/i), { target: { value: 'Pass12!' } });

      fireEvent.click(screen.getByRole('button', { name: /Create Account/i }));

      await waitFor(() => {
        expect(screen.getByRole('alert')).toBeInTheDocument();
        expect(screen.getByText('Password must be at least 8 characters in length.')).toBeInTheDocument();
      });

      expect(registerSpy).not.toHaveBeenCalled();
    });

    it('accepts an 8-character password and submits registration payload', async () => {
      let submittedPayload: any = null;
      vi.spyOn(authService, 'register').mockImplementation(async (payload) => {
        submittedPayload = payload;
        return {
          success: true,
          data: {
            userId: 'new-user-id',
            email: payload.email,
            fullName: `${payload.firstName} ${payload.lastName}`,
            message: 'User registered.',
          },
          message: 'Success',
          errors: null,
        };
      });

      renderWithProviders(<RegisterPage />);

      fireEvent.change(screen.getByLabelText(/First Name/i), { target: { value: 'Jane' } });
      fireEvent.change(screen.getByLabelText(/Last Name/i), { target: { value: 'Smith' } });
      fireEvent.change(screen.getByLabelText(/Email Address/i), { target: { value: 'jane.smith@test.com' } });
      fireEvent.change(screen.getByLabelText(/^Password/i), { target: { value: 'Pass123!' } }); // 8 characters
      fireEvent.change(screen.getByLabelText(/Confirm Password/i), { target: { value: 'Pass123!' } });

      fireEvent.click(screen.getByRole('button', { name: /Create Account/i }));

      await waitFor(() => {
        expect(submittedPayload).not.toBeNull();
      });

      expect(submittedPayload).toEqual({
        firstName: 'Jane',
        lastName: 'Smith',
        email: 'jane.smith@test.com',
        password: 'Pass123!',
      });
      expect(screen.getByText('Account Created Successfully!')).toBeInTheDocument();
    });
  });
});
