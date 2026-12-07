import axios, {
  type AxiosError,
  type AxiosInstance,
  type InternalAxiosRequestConfig,
} from 'axios';
import { normalizeApiError } from './errorHandler';
import type { ApiResponse, RefreshTokenRequest, RefreshTokenResult } from './types';

/**
 * In-Memory Token & Tenant State Storage.
 *
 * SECURITY NOTICE:
 * To protect against XSS token exfiltration, refresh tokens and access tokens are strictly
 * held in memory within this module scope and NEVER persisted to localStorage or sessionStorage.
 *
 * Limitation: Hard page reloads clear in-memory state, requiring the user to re-authenticate
 * (or utilize secure HttpOnly cookies in production architectures).
 */
interface TokenState {
  accessToken: string | null;
  refreshToken: string | null;
  activeOrganizationId: string | null;
}

let tokenState: TokenState = {
  accessToken: null,
  refreshToken: null,
  activeOrganizationId: null,
};

type SessionExpiredHandler = () => void;
const sessionExpiredHandlers: Set<SessionExpiredHandler> = new Set();

export const tokenStorage = {
  getAccessToken: (): string | null => tokenState.accessToken,
  getRefreshToken: (): string | null => tokenState.refreshToken,
  getActiveOrganizationId: (): string | null => tokenState.activeOrganizationId,

  setTokens: (params: {
    accessToken: string | null;
    refreshToken: string | null;
    activeOrganizationId?: string | null;
  }) => {
    tokenState = {
      accessToken: params.accessToken,
      refreshToken: params.refreshToken,
      activeOrganizationId:
        params.activeOrganizationId !== undefined
          ? params.activeOrganizationId
          : tokenState.activeOrganizationId,
    };
  },

  setActiveOrganizationId: (orgId: string | null) => {
    tokenState.activeOrganizationId = orgId;
  },

  clearTokens: () => {
    tokenState = {
      accessToken: null,
      refreshToken: null,
      activeOrganizationId: null,
    };
  },

  onSessionExpired: (handler: SessionExpiredHandler) => {
    sessionExpiredHandlers.add(handler);
    return () => {
      sessionExpiredHandlers.delete(handler);
    };
  },

  notifySessionExpired: () => {
    sessionExpiredHandlers.forEach((handler) => {
      try {
        handler();
      } catch (err) {
        console.error('Error executing session expired handler:', err);
      }
    });
  },
};

const apiBaseUrl = import.meta.env.VITE_API_BASE_URL || '/api';

export const apiClient: AxiosInstance = axios.create({
  baseURL: apiBaseUrl,
  headers: {
    'Content-Type': 'application/json',
    Accept: 'application/json',
  },
  timeout: 15000,
});

// Standalone Axios instance for refresh to avoid response interceptor loop
export const refreshClient: AxiosInstance = axios.create({
  baseURL: apiBaseUrl,
  headers: {
    'Content-Type': 'application/json',
    Accept: 'application/json',
  },
  timeout: 15000,
});

// Concurrency control for silent refresh & shared session mutations
let isRefreshing = false;
let refreshPromise: Promise<string> | null = null;
let sessionMutationQueue: Promise<unknown> = Promise.resolve();
let activeSessionMutationDepth = 0;

/**
 * Serializes session-mutating operations (organization selection, organization switching,
 * logout, and background silent token refresh) so two operations never submit the same
 * single-use refresh token concurrently.
 */
export const runSessionMutation = <T>(operation: () => Promise<T>): Promise<T> => {
  const next = sessionMutationQueue.then(async () => {
    activeSessionMutationDepth += 1;
    try {
      return await operation();
    } finally {
      activeSessionMutationDepth -= 1;
    }
  });

  sessionMutationQueue = next.catch(() => undefined);
  return next;
};

/**
 * Waits for any in-flight silent token refresh to settle before reading
 * the current refresh token for organization switching or logout.
 */
export const waitForPendingRefresh = async (): Promise<void> => {
  if (refreshPromise) {
    try {
      await refreshPromise;
    } catch {
      // Refresh failure handles token clearing safely
    }
  }
};

const extractBearerToken = (authHeader: unknown): string | null => {
  if (typeof authHeader !== 'string') return null;
  if (!authHeader.startsWith('Bearer ')) return null;
  return authHeader.slice(7).trim() || null;
};

// Request Interceptor: attach in-memory Bearer token
apiClient.interceptors.request.use(
  (config: InternalAxiosRequestConfig) => {
    const token = tokenStorage.getAccessToken();
    if (token && config.headers) {
      config.headers.Authorization = `Bearer ${token}`;
    }
    return config;
  },
  (error) => Promise.reject(normalizeApiError(error))
);

// Response Interceptor: handle 401 with silent token refresh queue
apiClient.interceptors.response.use(
  (response) => response,
  async (error: AxiosError) => {
    const originalRequest = error.config as InternalAxiosRequestConfig & { _retry?: boolean };

    // If no response or not a 401, reject immediately with normalized error
    if (!error.response || error.response.status !== 401) {
      return Promise.reject(normalizeApiError(error));
    }

    const requestUrl = originalRequest?.url || '';

    // Prevent refresh recursion for authentication endpoints
    const isAuthEndpoint =
      requestUrl.includes('/auth/login') ||
      requestUrl.includes('/auth/register') ||
      requestUrl.includes('/auth/refresh') ||
      requestUrl.includes('/auth/logout');

    if (isAuthEndpoint || originalRequest?._retry) {
      return Promise.reject(normalizeApiError(error));
    }

    const initialRefreshToken = tokenStorage.getRefreshToken();
    if (!initialRefreshToken) {
      tokenStorage.clearTokens();
      tokenStorage.notifySessionExpired();
      return Promise.reject(normalizeApiError(error));
    }

    const failedAccessToken = extractBearerToken(originalRequest?.headers?.Authorization);
    originalRequest._retry = true;

    const executeRefresh = async (): Promise<string> => {
      const currentAccessToken = tokenStorage.getAccessToken();
      const currentRefreshToken = tokenStorage.getRefreshToken();

      // If logout cleared the session while we waited in the queue, do not refresh or restore tokens
      if (!currentRefreshToken) {
        throw new Error('Authentication session has ended.');
      }

      // If another operation (e.g. selectOrganization) already rotated the access token while we waited,
      // reuse the newer valid access token instead of issuing a redundant refresh request.
      if (currentAccessToken && failedAccessToken && currentAccessToken !== failedAccessToken) {
        return currentAccessToken;
      }

      const refreshTokenUsed = currentRefreshToken;

      try {
        const payload: RefreshTokenRequest = {
          refreshToken: refreshTokenUsed,
          organizationId: tokenStorage.getActiveOrganizationId(),
        };

        const response = await refreshClient.post<ApiResponse<RefreshTokenResult>>(
          '/auth/refresh',
          payload
        );

        const result = response.data?.data;
        if (!result || !result.accessToken || !result.refreshToken) {
          throw new Error('Invalid token refresh response from server.');
        }

        // Guard against restoring tokens if session was cleared while request was in flight
        if (tokenStorage.getRefreshToken() === null) {
          throw new Error('Authentication session was cleared during refresh.');
        }

        tokenStorage.setTokens({
          accessToken: result.accessToken,
          refreshToken: result.refreshToken,
        });

        return result.accessToken;
      } catch (refreshErr) {
        // Safe token clearing: only clear and notify if the refresh token has NOT already been
        // replaced by another successful operation (e.g. organization switch) or cleared by logout.
        const latestRefreshToken = tokenStorage.getRefreshToken();
        if (latestRefreshToken !== null && latestRefreshToken === refreshTokenUsed) {
          tokenStorage.clearTokens();
          tokenStorage.notifySessionExpired();
        }
        throw refreshErr;
      }
    };

    try {
      if (!isRefreshing) {
        isRefreshing = true;
        const shouldRunReentrantly =
          activeSessionMutationDepth > 0 && requestUrl.includes('/auth/select-organization');

        refreshPromise = (async () => {
          try {
            return shouldRunReentrantly
              ? await executeRefresh()
              : await runSessionMutation(executeRefresh);
          } finally {
            isRefreshing = false;
            refreshPromise = null;
          }
        })();
      }

      // Wait for the single ongoing refresh to resolve
      const newAccessToken = await refreshPromise;

      // If retrying organization selection after a 401 refresh, update the body's
      // currentRefreshToken so we never replay the just-rotated refresh token.
      if (requestUrl.includes('/auth/select-organization') && originalRequest.data) {
        const latestRefreshToken = tokenStorage.getRefreshToken();
        if (latestRefreshToken) {
          if (typeof originalRequest.data === 'string') {
            try {
              const parsed = JSON.parse(originalRequest.data);
              parsed.currentRefreshToken = latestRefreshToken;
              originalRequest.data = JSON.stringify(parsed);
            } catch {
              // Keep original payload if not JSON
            }
          } else if (typeof originalRequest.data === 'object') {
            (originalRequest.data as Record<string, unknown>).currentRefreshToken = latestRefreshToken;
          }
        }
      }

      // Retry original request with newly issued access token
      if (originalRequest.headers) {
        originalRequest.headers.Authorization = `Bearer ${newAccessToken}`;
      }
      return apiClient(originalRequest);
    } catch (refreshErr) {
      return Promise.reject(normalizeApiError(refreshErr));
    }
  }
);

export default apiClient;
