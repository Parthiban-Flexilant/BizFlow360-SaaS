import { describe, it, expect, beforeEach } from 'vitest';
import { tokenStorage } from '../api/apiClient';

describe('Token Storage Security & In-Memory Isolation', () => {
  beforeEach(() => {
    localStorage.clear();
    sessionStorage.clear();
    tokenStorage.clearTokens();
  });

  it('Scenario 12: In-memory token storage does not persist tokens in localStorage or sessionStorage', () => {
    tokenStorage.setTokens({
      accessToken: 'access-jwt-token-123',
      refreshToken: 'refresh-token-opaque-abc',
      activeOrganizationId: 'org-uuid-999',
    });

    expect(tokenStorage.getAccessToken()).toBe('access-jwt-token-123');
    expect(tokenStorage.getRefreshToken()).toBe('refresh-token-opaque-abc');
    expect(tokenStorage.getActiveOrganizationId()).toBe('org-uuid-999');

    // Verify localStorage contains zero tokens
    expect(localStorage.getItem('accessToken')).toBeNull();
    expect(localStorage.getItem('refreshToken')).toBeNull();
    expect(localStorage.getItem('token')).toBeNull();
    expect(localStorage.getItem('bizflow360_session_token')).toBeNull();

    // Verify sessionStorage contains zero tokens
    expect(sessionStorage.getItem('accessToken')).toBeNull();
    expect(sessionStorage.getItem('refreshToken')).toBeNull();
    expect(sessionStorage.getItem('token')).toBeNull();
    expect(sessionStorage.getItem('bizflow360_session_token')).toBeNull();
  });

  it('clearing tokens completely resets in-memory credentials', () => {
    tokenStorage.setTokens({
      accessToken: 'temp-token',
      refreshToken: 'temp-refresh',
      activeOrganizationId: 'temp-org',
    });

    tokenStorage.clearTokens();

    expect(tokenStorage.getAccessToken()).toBeNull();
    expect(tokenStorage.getRefreshToken()).toBeNull();
    expect(tokenStorage.getActiveOrganizationId()).toBeNull();
  });

  it('triggers registered session expiration handlers', () => {
    let handlerCalled = false;
    const unsubscribe = tokenStorage.onSessionExpired(() => {
      handlerCalled = true;
    });

    tokenStorage.notifySessionExpired();
    expect(handlerCalled).toBe(true);

    // Unsubscribe works
    handlerCalled = false;
    unsubscribe();
    tokenStorage.notifySessionExpired();
    expect(handlerCalled).toBe(false);
  });
});
