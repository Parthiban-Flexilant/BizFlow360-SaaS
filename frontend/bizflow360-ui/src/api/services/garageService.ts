import apiClient from '../apiClient';
import type { ApiResponse } from '../types';
import type {
  CreateCustomerRequest,
  CreateJobCardRequest,
  CreateVehicleRequest,
  GarageBranchDto,
  GarageCustomerDto,
  GarageJobCardDetailDto,
  GarageJobCardStatus,
  GarageJobCardSummaryDto,
  GaragePagedResult,
  GarageVehicleDto,
  GenerateInvoiceRequest,
  RecordPaymentRequest,
  TransitionJobCardStatusRequest,
  UpdateCustomerRequest,
  UpdateJobCardRequest,
  UpdateVehicleRequest,
} from '../types/garage';

export const garageService = {
  async getBranches(signal?: AbortSignal): Promise<ApiResponse<GarageBranchDto[]>> {
    const response = await apiClient.get<ApiResponse<GarageBranchDto[]>>('/garage/branches', { signal });
    return response.data;
  },

  async getCustomers(
    params?: { search?: string; page?: number; pageSize?: number },
    signal?: AbortSignal
  ): Promise<ApiResponse<GaragePagedResult<GarageCustomerDto>>> {
    const response = await apiClient.get<ApiResponse<GaragePagedResult<GarageCustomerDto>>>(
      '/garage/customers',
      {
        params: {
          search: params?.search || undefined,
          page: params?.page ?? 1,
          pageSize: params?.pageSize ?? 20,
        },
        signal,
      }
    );
    return response.data;
  },

  async getCustomerById(
    id: string,
    signal?: AbortSignal
  ): Promise<ApiResponse<GarageCustomerDto>> {
    const response = await apiClient.get<ApiResponse<GarageCustomerDto>>(
      `/garage/customers/${id}`,
      { signal }
    );
    return response.data;
  },

  async createCustomer(
    payload: CreateCustomerRequest,
    signal?: AbortSignal
  ): Promise<ApiResponse<GarageCustomerDto>> {
    const response = await apiClient.post<ApiResponse<GarageCustomerDto>>(
      '/garage/customers',
      payload,
      { signal }
    );
    return response.data;
  },

  async updateCustomer(
    id: string,
    payload: UpdateCustomerRequest,
    signal?: AbortSignal
  ): Promise<ApiResponse<GarageCustomerDto>> {
    const response = await apiClient.put<ApiResponse<GarageCustomerDto>>(
      `/garage/customers/${id}`,
      payload,
      { signal }
    );
    return response.data;
  },

  async getCustomerVehicles(
    customerId: string,
    signal?: AbortSignal
  ): Promise<ApiResponse<GarageVehicleDto[]>> {
    const response = await apiClient.get<ApiResponse<GarageVehicleDto[]>>(
      `/garage/customers/${customerId}/vehicles`,
      { signal }
    );
    return response.data;
  },

  async createVehicle(
    payload: CreateVehicleRequest,
    signal?: AbortSignal
  ): Promise<ApiResponse<GarageVehicleDto>> {
    const response = await apiClient.post<ApiResponse<GarageVehicleDto>>(
      '/garage/vehicles',
      payload,
      { signal }
    );
    return response.data;
  },

  async updateVehicle(
    id: string,
    payload: UpdateVehicleRequest,
    signal?: AbortSignal
  ): Promise<ApiResponse<GarageVehicleDto>> {
    const response = await apiClient.put<ApiResponse<GarageVehicleDto>>(
      `/garage/vehicles/${id}`,
      payload,
      { signal }
    );
    return response.data;
  },

  async getVehicleHistory(
    id: string,
    signal?: AbortSignal
  ): Promise<ApiResponse<GarageJobCardSummaryDto[]>> {
    const response = await apiClient.get<ApiResponse<GarageJobCardSummaryDto[]>>(
      `/garage/vehicles/${id}/history`,
      { signal }
    );
    return response.data;
  },

  async getJobCards(
    params?: {
      status?: GarageJobCardStatus | '';
      search?: string;
      page?: number;
      pageSize?: number;
    },
    signal?: AbortSignal
  ): Promise<ApiResponse<GaragePagedResult<GarageJobCardSummaryDto>>> {
    const response = await apiClient.get<ApiResponse<GaragePagedResult<GarageJobCardSummaryDto>>>(
      '/garage/job-cards',
      {
        params: {
          status: params?.status || undefined,
          search: params?.search || undefined,
          page: params?.page ?? 1,
          pageSize: params?.pageSize ?? 20,
        },
        signal,
      }
    );
    return response.data;
  },

  async getJobCardById(
    id: string,
    signal?: AbortSignal
  ): Promise<ApiResponse<GarageJobCardDetailDto>> {
    const response = await apiClient.get<ApiResponse<GarageJobCardDetailDto>>(
      `/garage/job-cards/${id}`,
      { signal }
    );
    return response.data;
  },

  async createJobCard(
    payload: CreateJobCardRequest,
    signal?: AbortSignal
  ): Promise<ApiResponse<GarageJobCardDetailDto>> {
    const response = await apiClient.post<ApiResponse<GarageJobCardDetailDto>>(
      '/garage/job-cards',
      payload,
      { signal }
    );
    return response.data;
  },

  async updateJobCard(
    id: string,
    payload: UpdateJobCardRequest,
    signal?: AbortSignal
  ): Promise<ApiResponse<GarageJobCardDetailDto>> {
    const response = await apiClient.put<ApiResponse<GarageJobCardDetailDto>>(
      `/garage/job-cards/${id}`,
      payload,
      { signal }
    );
    return response.data;
  },

  async transitionJobCardStatus(
    id: string,
    payload: TransitionJobCardStatusRequest,
    signal?: AbortSignal
  ): Promise<ApiResponse<GarageJobCardDetailDto>> {
    const response = await apiClient.patch<ApiResponse<GarageJobCardDetailDto>>(
      `/garage/job-cards/${id}/status`,
      payload,
      { signal }
    );
    return response.data;
  },

  async generateInvoice(
    id: string,
    payload: GenerateInvoiceRequest,
    signal?: AbortSignal
  ): Promise<ApiResponse<GarageJobCardDetailDto>> {
    const response = await apiClient.post<ApiResponse<GarageJobCardDetailDto>>(
      `/garage/job-cards/${id}/invoice`,
      payload,
      { signal }
    );
    return response.data;
  },

  async recordPayment(
    id: string,
    payload: RecordPaymentRequest,
    signal?: AbortSignal
  ): Promise<ApiResponse<GarageJobCardDetailDto>> {
    const response = await apiClient.post<ApiResponse<GarageJobCardDetailDto>>(
      `/garage/job-cards/${id}/payments`,
      payload,
      { signal }
    );
    return response.data;
  },
};

export default garageService;
