import apiClient from '../apiClient';
import type { ApiResponse, OrganizationMembershipDto } from '../types';

export const organizationService = {
  /**
   * Retrieves all organization memberships for the authenticated user.
   */
  async getUserOrganizations(signal?: AbortSignal): Promise<ApiResponse<OrganizationMembershipDto[]>> {
    const response = await apiClient.get<ApiResponse<OrganizationMembershipDto[]>>('/organizations', {
      signal,
    });
    return response.data;
  },
};

export default organizationService;
