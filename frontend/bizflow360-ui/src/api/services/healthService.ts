import apiClient from '../apiClient';
import type { ApiResponse, HealthReport } from '../types';

/**
 * Service for communicating with backend health and readiness endpoints.
 * All methods accept an optional AbortSignal for cancellation.
 */
export const healthService = {
  /**
   * Fetches detailed health report including MySQL 8.4 database status and subsystem checks.
   */
  async getHealthReport(signal?: AbortSignal): Promise<ApiResponse<HealthReport>> {
    const response = await apiClient.get<ApiResponse<HealthReport>>('/health', {
      signal,
    });
    return response.data;
  },

  /**
   * Quick ping to probe backend availability without full diagnostics.
   */
  async ping(signal?: AbortSignal): Promise<boolean> {
    try {
      const response = await apiClient.get<ApiResponse<HealthReport>>('/health', {
        signal,
        timeout: 5000,
      });
      return response.status === 200 && response.data.success;
    } catch {
      return false;
    }
  },
};
