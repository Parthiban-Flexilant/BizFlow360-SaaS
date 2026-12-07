import apiClient from '../apiClient';
import type { ApiResponse } from '../types';

export interface TenantDto {
  id: string;
  name: string;
  slug: string;
  connectionString?: string;
  isActive: boolean;
  createdAtUtc: string;
}

export interface CreateTenantPayload {
  name: string;
  slug: string;
  adminEmail: string;
}

export interface CreateTenantResult {
  tenantId: string;
  name: string;
  slug: string;
}

/**
 * Service for interacting with tenant management endpoints.
 * Supports AbortSignal for request cancellation.
 */
export const tenantService = {
  /**
   * Fetches tenant details by ID.
   */
  async getTenantById(id: string, signal?: AbortSignal): Promise<ApiResponse<TenantDto>> {
    const response = await apiClient.get<ApiResponse<TenantDto>>(`/tenants/${id}`, {
      signal,
    });
    return response.data;
  },

  /**
   * Provisions a new tenant instance.
   */
  async createTenant(payload: CreateTenantPayload, signal?: AbortSignal): Promise<ApiResponse<CreateTenantResult>> {
    const response = await apiClient.post<ApiResponse<CreateTenantResult>>('/tenants', payload, {
      signal,
    });
    return response.data;
  },
};
