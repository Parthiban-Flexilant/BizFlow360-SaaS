import apiClient from '../apiClient';
import type {
  ApiResponse,
  LoginRequest,
  LoginResult,
  OnboardOrganizationRequest,
  OnboardOrganizationResult,
  RefreshTokenRequest,
  RefreshTokenResult,
  RegisterRequest,
  RegisterResult,
  RevokeTokenRequest,
  RevokeTokenResult,
  SelectOrganizationRequest,
  SelectOrganizationResult,
} from '../types';

export const authService = {
  /**
   * Registers a new platform user.
   */
  async register(
    payload: RegisterRequest,
    signal?: AbortSignal
  ): Promise<ApiResponse<RegisterResult>> {
    const response = await apiClient.post<ApiResponse<RegisterResult>>('/auth/register', payload, {
      signal,
    });
    return response.data;
  },

  /**
   * Authenticates user credentials.
   */
  async login(payload: LoginRequest, signal?: AbortSignal): Promise<ApiResponse<LoginResult>> {
    const response = await apiClient.post<ApiResponse<LoginResult>>('/auth/login', payload, {
      signal,
    });
    return response.data;
  },

  /**
   * Selects an active organization for multi-organization users.
   */
  async selectOrganization(
    payload: SelectOrganizationRequest,
    signal?: AbortSignal
  ): Promise<ApiResponse<SelectOrganizationResult>> {
    const response = await apiClient.post<ApiResponse<SelectOrganizationResult>>(
      '/auth/select-organization',
      payload,
      { signal }
    );
    return response.data;
  },

  /**
   * Onboards a new organization for users with zero organizations.
   */
  async onboardOrganization(
    payload: OnboardOrganizationRequest,
    signal?: AbortSignal
  ): Promise<ApiResponse<OnboardOrganizationResult>> {
    const response = await apiClient.post<ApiResponse<OnboardOrganizationResult>>(
      '/auth/onboard-organization',
      payload,
      { signal }
    );
    return response.data;
  },

  /**
   * Rotates refresh token and issues fresh access and refresh tokens.
   */
  async refreshToken(
    payload: RefreshTokenRequest,
    signal?: AbortSignal
  ): Promise<ApiResponse<RefreshTokenResult>> {
    const response = await apiClient.post<ApiResponse<RefreshTokenResult>>('/auth/refresh', payload, {
      signal,
    });
    return response.data;
  },

  /**
   * Revokes refresh token and terminates active session.
   */
  async logout(
    payload: RevokeTokenRequest,
    signal?: AbortSignal
  ): Promise<ApiResponse<RevokeTokenResult>> {
    const response = await apiClient.post<ApiResponse<RevokeTokenResult>>('/auth/logout', payload, {
      signal,
    });
    return response.data;
  },
};

export default authService;
