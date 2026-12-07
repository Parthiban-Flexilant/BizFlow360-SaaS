import { describe, it, expect, beforeEach, vi } from 'vitest';
import type { AxiosResponse, InternalAxiosRequestConfig } from 'axios';
import { apiClient, refreshClient, tokenStorage } from '../api/apiClient';

describe('apiClient & 401 Silent Refresh Queue', () => {
  beforeEach(() => {
    vi.restoreAllMocks();
    tokenStorage.clearTokens();
  });

  it('attaches in-memory Bearer token to outgoing request headers', async () => {
    tokenStorage.setTokens({
      accessToken: 'valid-test-access-token',
      refreshToken: 'valid-test-refresh-token',
    });

    let capturedHeaders: any;
    apiClient.defaults.adapter = async (config: InternalAxiosRequestConfig): Promise<AxiosResponse> => {
      capturedHeaders = config.headers;
      return {
        data: { success: true, data: 'ok' },
        status: 200,
        statusText: 'OK',
        headers: {},
        config,
      };
    };

    const res = await apiClient.get('/test-endpoint');

    expect(res.data.data).toBe('ok');
    expect(capturedHeaders?.Authorization).toBe('Bearer valid-test-access-token');
  });

  it('Scenario 5: Token refresh succeeds and updates access token', async () => {
    tokenStorage.setTokens({
      accessToken: 'expired-access-token',
      refreshToken: 'valid-refresh-token',
      activeOrganizationId: 'org-test-1',
    });

    let refreshCalled = false;
    let refreshPayload: any = null;

    refreshClient.defaults.adapter = async (config: InternalAxiosRequestConfig): Promise<AxiosResponse> => {
      refreshCalled = true;
      refreshPayload = JSON.parse(config.data as string);
      return {
        data: {
          success: true,
          data: {
            accessToken: 'fresh-new-access-token',
            refreshToken: 'fresh-new-refresh-token',
            accessTokenExpiresAtUtc: '2026-12-01T00:00:00Z',
            refreshTokenExpiresAtUtc: '2026-12-07T00:00:00Z',
          },
        },
        status: 200,
        statusText: 'OK',
        headers: {},
        config,
      };
    };

    let attemptCount = 0;
    apiClient.defaults.adapter = async (config: InternalAxiosRequestConfig): Promise<AxiosResponse> => {
      attemptCount++;
      if (attemptCount === 1) {
        // Return 401 on first attempt
        const error: any = new Error('Request failed with status code 401');
        error.isAxiosError = true;
        error.config = config;
        error.response = {
          status: 401,
          statusText: 'Unauthorized',
          data: { success: false, message: 'Token expired' },
          headers: {},
          config,
        };
        throw error;
      }

      // Second attempt (retry with new token)
      return {
        data: { success: true, data: 'protected-data' },
        status: 200,
        statusText: 'OK',
        headers: {},
        config,
      };
    };

    const response = await apiClient.get('/protected-resource');

    expect(response.data.data).toBe('protected-data');
    expect(refreshCalled).toBe(true);
    expect(refreshPayload).toEqual({
      refreshToken: 'valid-refresh-token',
      organizationId: 'org-test-1',
    });

    // In-memory token storage must be updated
    expect(tokenStorage.getAccessToken()).toBe('fresh-new-access-token');
    expect(tokenStorage.getRefreshToken()).toBe('fresh-new-refresh-token');
  });

  it('Scenario 7: Concurrent 401s trigger only one refresh request', async () => {
    tokenStorage.setTokens({
      accessToken: 'stale-token',
      refreshToken: 'active-refresh-token',
      activeOrganizationId: 'org-test-1',
    });

    let refreshCallCount = 0;
    refreshClient.defaults.adapter = async (config: InternalAxiosRequestConfig): Promise<AxiosResponse> => {
      refreshCallCount++;
      // Simulate network delay
      await new Promise((res) => setTimeout(res, 50));
      return {
        data: {
          success: true,
          data: {
            accessToken: 'shared-fresh-token',
            refreshToken: 'shared-fresh-refresh',
            accessTokenExpiresAtUtc: '2026-12-01T00:00:00Z',
            refreshTokenExpiresAtUtc: '2026-12-07T00:00:00Z',
          },
        },
        status: 200,
        statusText: 'OK',
        headers: {},
        config,
      };
    };

    const attempts = new Map<string, number>();
    apiClient.defaults.adapter = async (config: InternalAxiosRequestConfig): Promise<AxiosResponse> => {
      const url = config.url || '';
      const count = (attempts.get(url) || 0) + 1;
      attempts.set(url, count);

      if (count === 1) {
        const error: any = new Error('Unauthorized');
        error.isAxiosError = true;
        error.config = config;
        error.response = {
          status: 401,
          statusText: 'Unauthorized',
          data: { success: false, message: 'Unauthorized' },
          headers: {},
          config,
        };
        throw error;
      }

      return {
        data: { success: true, data: `data-for-${url}` },
        status: 200,
        statusText: 'OK',
        headers: {},
        config,
      };
    };

    // Fire 3 concurrent requests that both trigger 401
    const [res1, res2, res3] = await Promise.all([
      apiClient.get('/resource-1'),
      apiClient.get('/resource-2'),
      apiClient.get('/resource-3'),
    ]);

    expect(res1.data.data).toBe('data-for-/resource-1');
    expect(res2.data.data).toBe('data-for-/resource-2');
    expect(res3.data.data).toBe('data-for-/resource-3');

    // ONLY ONE refresh call should have been initiated!
    expect(refreshCallCount).toBe(1);
    expect(tokenStorage.getAccessToken()).toBe('shared-fresh-token');
  });

  it('Scenario 6: Expired session (failed refresh) clears state and notifies session expired', async () => {
    tokenStorage.setTokens({
      accessToken: 'expired-token',
      refreshToken: 'expired-or-revoked-refresh-token',
    });

    let sessionExpiredCalled = false;
    tokenStorage.onSessionExpired(() => {
      sessionExpiredCalled = true;
    });

    // Mock refreshClient returning 401 (refresh token expired/revoked)
    refreshClient.defaults.adapter = async (config: InternalAxiosRequestConfig): Promise<AxiosResponse> => {
      const error: any = new Error('Invalid or expired refresh token');
      error.isAxiosError = true;
      error.config = config;
      error.response = {
        status: 401,
        statusText: 'Unauthorized',
        data: { success: false, message: 'Invalid or expired refresh token.' },
        headers: {},
        config,
      };
      throw error;
    };

    apiClient.defaults.adapter = async (config: InternalAxiosRequestConfig): Promise<AxiosResponse> => {
      const error: any = new Error('Unauthorized');
      error.isAxiosError = true;
      error.config = config;
      error.response = {
        status: 401,
        statusText: 'Unauthorized',
        data: { success: false, message: 'Unauthorized' },
        headers: {},
        config,
      };
      throw error;
    };

    await expect(apiClient.get('/protected-api')).rejects.toThrow();

    // Verification: tokens must be purged from memory and session expired event emitted
    expect(tokenStorage.getAccessToken()).toBeNull();
    expect(tokenStorage.getRefreshToken()).toBeNull();
    expect(sessionExpiredCalled).toBe(true);
  });

  it('does not attempt token refresh on authentication endpoints to prevent loops', async () => {
    let refreshCalled = false;
    refreshClient.defaults.adapter = async (config: InternalAxiosRequestConfig): Promise<AxiosResponse> => {
      refreshCalled = true;
      return {
        data: {},
        status: 200,
        statusText: 'OK',
        headers: {},
        config,
      };
    };

    apiClient.defaults.adapter = async (config: InternalAxiosRequestConfig): Promise<AxiosResponse> => {
      const error: any = new Error('Unauthorized');
      error.isAxiosError = true;
      error.config = config;
      error.response = {
        status: 401,
        statusText: 'Unauthorized',
        data: { success: false, message: 'Invalid credentials' },
        headers: {},
        config,
      };
      throw error;
    };

    await expect(apiClient.post('/auth/login', {})).rejects.toThrow();
    expect(refreshCalled).toBe(false);
  });
});
