import React from 'react';
import { describe, it, expect, beforeEach, vi, afterEach } from 'vitest';
import { render, screen, fireEvent, waitFor } from '@testing-library/react';
import { MemoryRouter } from 'react-router-dom';
import { AuthProvider, useAuth } from '../context/AuthContext';
import { ToastProvider } from '../context/ToastContext';
import { ThemeProvider } from '../context/ThemeContext';
import { authService } from '../api/services/authService';
import apiClient, { refreshClient, tokenStorage } from '../api/apiClient';

function createDeferred<T>() {
  let resolve!: (value: T | PromiseLike<T>) => void;
  let reject!: (reason?: unknown) => void;
  const promise = new Promise<T>((res, rej) => {
    resolve = res;
    reject = rej;
  });
  return { promise, resolve, reject };
}

const renderWithProviders = (ui: React.ReactElement) => {
  return render(
    <ThemeProvider>
      <ToastProvider>
        <AuthProvider>
          <MemoryRouter>{ui}</MemoryRouter>
        </AuthProvider>
      </ToastProvider>
    </ThemeProvider>
  );
};

describe('Frontend Policy C Token Family & Concurrency Coordination', () => {
  const originalAdapter = apiClient.defaults.adapter;

  beforeEach(() => {
    vi.restoreAllMocks();
    tokenStorage.clearTokens();
    apiClient.defaults.adapter = originalAdapter;
  });

  afterEach(() => {
    apiClient.defaults.adapter = originalAdapter;
  });

  it('preserves existing valid tokens and active organization when organization switch fails', async () => {
    tokenStorage.setTokens({
      accessToken: 'alpha-access-token',
      refreshToken: 'alpha-refresh-token',
      activeOrganizationId: 'org-alpha',
    });

    vi.spyOn(authService, 'selectOrganization').mockRejectedValueOnce(
      new Error('You do not have active access to the specified organization.')
    );

    let caughtError: Error | null = null;
    const TestSwitch = () => {
      const { selectOrganization } = useAuth();
      return (
        <button
          onClick={async () => {
            try {
              await selectOrganization('org-forbidden');
            } catch (e) {
              caughtError = e as Error;
            }
          }}
        >
          Switch Forbidden
        </button>
      );
    };

    renderWithProviders(<TestSwitch />);
    fireEvent.click(screen.getByText('Switch Forbidden'));

    await waitFor(() => {
      expect(caughtError).not.toBeNull();
    });

    expect(tokenStorage.getAccessToken()).toBe('alpha-access-token');
    expect(tokenStorage.getRefreshToken()).toBe('alpha-refresh-token');
    expect(tokenStorage.getActiveOrganizationId()).toBe('org-alpha');
  });

  it('rejects organization selection without calling API when refresh token is missing', async () => {
    tokenStorage.setTokens({
      accessToken: 'only-access-no-refresh',
      refreshToken: null,
      activeOrganizationId: null,
    });

    const selectSpy = vi.spyOn(authService, 'selectOrganization');

    let caughtError: Error | null = null;
    const TestMissingRefresh = () => {
      const { selectOrganization } = useAuth();
      return (
        <button
          onClick={async () => {
            try {
              await selectOrganization('org-alpha');
            } catch (e) {
              caughtError = e as Error;
            }
          }}
        >
          Select Without Refresh
        </button>
      );
    };

    renderWithProviders(<TestMissingRefresh />);
    fireEvent.click(screen.getByText('Select Without Refresh'));

    await waitFor(() => {
      expect(caughtError?.message).toMatch(/session is missing/i);
    });
    expect(selectSpy).not.toHaveBeenCalled();
  });

  it('prevents background 401 refresh racing with organization switch from clearing RT_Beta or emitting false sessionExpired', async () => {
    tokenStorage.setTokens({
      accessToken: 'AT_1',
      refreshToken: 'RT_1',
      activeOrganizationId: 'org-alpha',
    });

    const sessionExpiredSpy = vi.fn();
    const unsubscribe = tokenStorage.onSessionExpired(sessionExpiredSpy);

    const bgRequestDeferred = createDeferred<never>();
    const switchDeferred = createDeferred<{
      success: boolean;
      data: {
        accessToken: string;
        refreshToken: string;
        accessTokenExpiresAtUtc: string;
        refreshTokenExpiresAtUtc: string;
        user: { id: string; email: string; fullName: string; isPlatformAdmin: boolean };
        selectedOrganization: { id: string; name: string; slug: string; role: string };
      };
      message: string;
      errors: null;
    }>();

    const refreshSpy = vi.spyOn(refreshClient, 'post').mockRejectedValue(
      new Error('Stale RT_1 rejected')
    );

    vi.spyOn(authService, 'selectOrganization').mockImplementationOnce(() => switchDeferred.promise);

    apiClient.defaults.adapter = async (config) => {
      if (config.url?.includes('/organizations') && config.headers?.Authorization === 'Bearer AT_1') {
        return bgRequestDeferred.promise;
      }
      return {
        data: { success: true, data: [] },
        status: 200,
        statusText: 'OK',
        headers: {},
        config,
      };
    };

    let switchPromise!: Promise<unknown>;
    const TestHarness = () => {
      const { selectOrganization } = useAuth();
      return (
        <button
          onClick={() => {
            switchPromise = selectOrganization('org-beta');
          }}
        >
          Switch Beta
        </button>
      );
    };

    renderWithProviders(<TestHarness />);

    // 1. Start background request using AT_1
    const bgPromise = apiClient.get('/organizations');

    // 2. Initiate organization switch using RT_1 while no refresh is in progress
    fireEvent.click(screen.getByText('Switch Beta'));

    // 3. Background request receives 401 while switch is still in flight
    bgRequestDeferred.reject({
      isAxiosError: true,
      config: { url: '/organizations', headers: { Authorization: 'Bearer AT_1' } },
      response: { status: 401, data: { message: 'Expired AT_1' } },
    });

    // 4. Switch succeeds and installs AT_Beta + RT_Beta
    switchDeferred.resolve({
      success: true,
      data: {
        accessToken: 'AT_Beta',
        refreshToken: 'RT_Beta',
        accessTokenExpiresAtUtc: '2026-12-03T12:00:00Z',
        refreshTokenExpiresAtUtc: '2026-12-10T12:00:00Z',
        user: { id: 'u1', email: 'u@test.com', fullName: 'User', isPlatformAdmin: false },
        selectedOrganization: { id: 'org-beta', name: 'Beta', slug: 'beta', role: 'Owner' },
      },
      message: 'Switched',
      errors: null,
    });

    await switchPromise;
    await bgPromise;

    // 5. Verify RT_Beta & AT_Beta remain intact, no stale RT_1 refresh was sent, and no false sessionExpired emitted
    expect(tokenStorage.getAccessToken()).toBe('AT_Beta');
    expect(tokenStorage.getRefreshToken()).toBe('RT_Beta');
    expect(tokenStorage.getActiveOrganizationId()).toBe('org-beta');
    expect(refreshSpy).not.toHaveBeenCalled();
    expect(sessionExpiredSpy).not.toHaveBeenCalled();

    unsubscribe();
  });

  it('waits for an already-in-progress refresh before reading currentRefreshToken for organization switching', async () => {
    tokenStorage.setTokens({
      accessToken: 'AT_1',
      refreshToken: 'RT_1',
      activeOrganizationId: 'org-alpha',
    });

    const refreshDeferred = createDeferred<{
      data: {
        success: boolean;
        data: {
          accessToken: string;
          refreshToken: string;
          accessTokenExpiresAtUtc: string;
          refreshTokenExpiresAtUtc: string;
        };
      };
    }>();

    vi.spyOn(refreshClient, 'post').mockImplementationOnce(() => refreshDeferred.promise);

    const selectSpy = vi.spyOn(authService, 'selectOrganization').mockResolvedValueOnce({
      success: true,
      data: {
        accessToken: 'AT_Beta',
        refreshToken: 'RT_Beta',
        accessTokenExpiresAtUtc: '2026-12-03T12:00:00Z',
        refreshTokenExpiresAtUtc: '2026-12-10T12:00:00Z',
        user: { id: 'u1', email: 'u@test.com', fullName: 'User', isPlatformAdmin: false },
        selectedOrganization: { id: 'org-beta', name: 'Beta', slug: 'beta', role: 'Owner' },
      },
      message: 'Switched',
      errors: null,
    });

    let callCount = 0;
    apiClient.defaults.adapter = async (config) => {
      callCount += 1;
      if (callCount === 1) {
        return Promise.reject({
          isAxiosError: true,
          config,
          response: { status: 401, data: { message: 'Expired' } },
        });
      }
      return { data: { success: true, data: [] }, status: 200, statusText: 'OK', headers: {}, config };
    };

    let switchPromise!: Promise<unknown>;
    const TestHarness = () => {
      const { selectOrganization } = useAuth();
      return (
        <button
          onClick={() => {
            switchPromise = selectOrganization('org-beta');
          }}
        >
          Switch After Refresh
        </button>
      );
    };

    renderWithProviders(<TestHarness />);

    // Start 401 refresh first
    const bgPromise = apiClient.get('/organizations');
    await waitFor(() => expect(refreshClient.post).toHaveBeenCalledTimes(1));

    // Trigger switch while refresh is in flight
    fireEvent.click(screen.getByText('Switch After Refresh'));
    expect(selectSpy).not.toHaveBeenCalled();

    // Complete refresh with RT_2
    refreshDeferred.resolve({
      data: {
        success: true,
        data: {
          accessToken: 'AT_2',
          refreshToken: 'RT_2',
          accessTokenExpiresAtUtc: '2026-12-03T12:00:00Z',
          refreshTokenExpiresAtUtc: '2026-12-10T12:00:00Z',
        },
      },
    });

    await Promise.all([bgPromise, switchPromise]);

    expect(selectSpy).toHaveBeenCalledWith({
      organizationId: 'org-beta',
      currentRefreshToken: 'RT_2',
    });
    expect(tokenStorage.getRefreshToken()).toBe('RT_Beta');
  });

  it('serializes two simultaneous organization switches so each uses the latest rotated refresh token', async () => {
    tokenStorage.setTokens({
      accessToken: 'AT_1',
      refreshToken: 'RT_1',
      activeOrganizationId: null,
    });

    const firstSwitchDeferred = createDeferred<{
      success: boolean;
      data: {
        accessToken: string;
        refreshToken: string;
        accessTokenExpiresAtUtc: string;
        refreshTokenExpiresAtUtc: string;
        user: { id: string; email: string; fullName: string; isPlatformAdmin: boolean };
        selectedOrganization: { id: string; name: string; slug: string; role: string };
      };
      message: string;
      errors: null;
    }>();

    const selectSpy = vi
      .spyOn(authService, 'selectOrganization')
      .mockImplementationOnce(() => firstSwitchDeferred.promise)
      .mockResolvedValueOnce({
        success: true,
        data: {
          accessToken: 'AT_Beta',
          refreshToken: 'RT_Beta',
          accessTokenExpiresAtUtc: '2026-12-03T12:00:00Z',
          refreshTokenExpiresAtUtc: '2026-12-10T12:00:00Z',
          user: { id: 'u1', email: 'u@test.com', fullName: 'User', isPlatformAdmin: false },
          selectedOrganization: { id: 'org-beta', name: 'Beta', slug: 'beta', role: 'Owner' },
        },
        message: 'Switched',
        errors: null,
      });

    let p1!: Promise<unknown>;
    let p2!: Promise<unknown>;
    const TestHarness = () => {
      const { selectOrganization } = useAuth();
      return (
        <button
          onClick={() => {
            p1 = selectOrganization('org-alpha');
            p2 = selectOrganization('org-beta');
          }}
        >
          Double Switch
        </button>
      );
    };

    renderWithProviders(<TestHarness />);
    fireEvent.click(screen.getByText('Double Switch'));

    await waitFor(() => expect(selectSpy).toHaveBeenCalledTimes(1));
    expect(selectSpy).toHaveBeenNthCalledWith(1, {
      organizationId: 'org-alpha',
      currentRefreshToken: 'RT_1',
    });

    firstSwitchDeferred.resolve({
      success: true,
      data: {
        accessToken: 'AT_Alpha',
        refreshToken: 'RT_Alpha',
        accessTokenExpiresAtUtc: '2026-12-03T12:00:00Z',
        refreshTokenExpiresAtUtc: '2026-12-10T12:00:00Z',
        user: { id: 'u1', email: 'u@test.com', fullName: 'User', isPlatformAdmin: false },
        selectedOrganization: { id: 'org-alpha', name: 'Alpha', slug: 'alpha', role: 'Owner' },
      },
      message: 'Switched',
      errors: null,
    });

    await Promise.all([p1, p2]);

    expect(selectSpy).toHaveBeenNthCalledWith(2, {
      organizationId: 'org-beta',
      currentRefreshToken: 'RT_Alpha',
    });
    expect(tokenStorage.getRefreshToken()).toBe('RT_Beta');
  });

  it('prevents a queued background 401 refresh from restoring tokens after logout completes', async () => {
    tokenStorage.setTokens({
      accessToken: 'AT_1',
      refreshToken: 'RT_1',
      activeOrganizationId: 'org-alpha',
    });

    const bgDeferred = createDeferred<never>();
    const logoutDeferred = createDeferred<{
      success: boolean;
      data: { isSuccess: boolean; message: string };
      message: string;
      errors: null;
    }>();

    const refreshSpy = vi.spyOn(refreshClient, 'post');
    vi.spyOn(authService, 'logout').mockImplementationOnce(() => logoutDeferred.promise);

    apiClient.defaults.adapter = async (config) => {
      if (config.url?.includes('/organizations')) {
        return bgDeferred.promise;
      }
      return { data: {}, status: 200, statusText: 'OK', headers: {}, config };
    };

    let logoutPromise!: Promise<void>;
    const TestHarness = () => {
      const { logout } = useAuth();
      return (
        <button
          onClick={() => {
            logoutPromise = logout();
          }}
        >
          Logout Now
        </button>
      );
    };

    renderWithProviders(<TestHarness />);

    const bgPromise = apiClient.get('/organizations').catch((e) => e);
    fireEvent.click(screen.getByText('Logout Now'));

    bgDeferred.reject({
      isAxiosError: true,
      config: { url: '/organizations', headers: { Authorization: 'Bearer AT_1' } },
      response: { status: 401, data: { message: 'Expired' } },
    });

    logoutDeferred.resolve({
      success: true,
      data: { isSuccess: true, message: 'Revoked' },
      message: 'Revoked',
      errors: null,
    });

    await Promise.all([logoutPromise, bgPromise]);

    expect(refreshSpy).not.toHaveBeenCalled();
    expect(tokenStorage.getAccessToken()).toBeNull();
    expect(tokenStorage.getRefreshToken()).toBeNull();
  });

  it('handles 401 retry inside AuthContext.selectOrganization without deadlocking and updates currentRefreshToken', async () => {
    tokenStorage.setTokens({
      accessToken: 'expired-access-token',
      refreshToken: 'initial-refresh-token',
      activeOrganizationId: 'org-alpha',
    });

    const refreshSpy = vi.spyOn(refreshClient, 'post').mockResolvedValueOnce({
      data: {
        success: true,
        data: {
          accessToken: 'refreshed-access-token',
          refreshToken: 'rotated-refresh-token',
          accessTokenExpiresAtUtc: '2026-12-03T12:00:00Z',
          refreshTokenExpiresAtUtc: '2026-12-10T12:00:00Z',
        },
        message: 'Refreshed',
        errors: null,
      },
    });

    let retryCount = 0;
    const retriedPayloads: Array<Record<string, unknown>> = [];

    apiClient.defaults.adapter = async (config) => {
      retryCount += 1;
      const body = typeof config.data === 'string' ? JSON.parse(config.data) : config.data;
      retriedPayloads.push(body);

      if (retryCount === 1) {
        return Promise.reject({
          isAxiosError: true,
          config,
          response: { status: 401, data: { message: 'Token expired' } },
        });
      }

      return {
        data: {
          success: true,
          data: {
            accessToken: 'beta-access-token',
            refreshToken: 'beta-refresh-token',
            accessTokenExpiresAtUtc: '2026-12-03T12:00:00Z',
            refreshTokenExpiresAtUtc: '2026-12-10T12:00:00Z',
            user: { id: 'u1', email: 'u@test.com', fullName: 'User', isPlatformAdmin: false },
            selectedOrganization: { id: 'org-beta', name: 'Beta', slug: 'beta', role: 'Owner' },
          },
          message: 'Switched',
          errors: null,
        },
        status: 200,
        statusText: 'OK',
        headers: {},
        config,
      };
    };

    let switchPromise!: Promise<unknown>;
    const TestHarness = () => {
      const { selectOrganization } = useAuth();
      return (
        <button
          onClick={() => {
            switchPromise = selectOrganization('org-beta');
          }}
        >
          Switch With 401
        </button>
      );
    };

    renderWithProviders(<TestHarness />);
    fireEvent.click(screen.getByText('Switch With 401'));

    await switchPromise;

    expect(refreshSpy).toHaveBeenCalledTimes(1);
    expect(retryCount).toBe(2);
    expect(retriedPayloads[1].currentRefreshToken).toBe('rotated-refresh-token');
    expect(tokenStorage.getRefreshToken()).toBe('beta-refresh-token');
    expect(tokenStorage.getActiveOrganizationId()).toBe('org-beta');
  });

  it('expires the session when a genuine invalid refresh token fails with no concurrent replacement', async () => {
    tokenStorage.setTokens({
      accessToken: 'expired-access-token',
      refreshToken: 'invalid-refresh-token',
      activeOrganizationId: 'org-alpha',
    });

    const sessionExpiredSpy = vi.fn();
    const unsubscribe = tokenStorage.onSessionExpired(sessionExpiredSpy);

    vi.spyOn(refreshClient, 'post').mockRejectedValueOnce(new Error('Invalid refresh token'));

    apiClient.defaults.adapter = async (config) =>
      Promise.reject({
        isAxiosError: true,
        config,
        response: { status: 401, data: { message: 'Unauthorized' } },
      });

    await expect(apiClient.get('/organizations')).rejects.toBeDefined();

    expect(tokenStorage.getAccessToken()).toBeNull();
    expect(tokenStorage.getRefreshToken()).toBeNull();
    expect(sessionExpiredSpy).toHaveBeenCalledTimes(1);

    unsubscribe();
  });
});
