import axios, { AxiosError } from 'axios';
import type { ApiError, ApiResponse } from './types';

/**
 * Normalizes any Axios, Network, or Server exception into a standardized ApiError.
 */
export function normalizeApiError(error: unknown): ApiError {
  if (axios.isCancel(error)) {
    return {
      message: 'Request was canceled.',
      isCanceled: true,
    };
  }

  if (axios.isAxiosError(error)) {
    const axiosError = error as AxiosError<ApiResponse<unknown>>;
    const response = axiosError.response;

    if (!response) {
      // Network failure, DNS resolution failure, or CORS blocked
      return {
        message: 'Cannot reach the BizFlow 360 API server. Please verify your connection or backend status.',
        isNetworkError: true,
      };
    }

    const statusCode = response.status;
    const responseData = response.data;

    let message = responseData?.message || axiosError.message;
    const errors: string[] = responseData?.errors || [];

    switch (statusCode) {
      case 400:
        message = message || 'Validation failed. Please review your input.';
        break;
      case 401:
        message = 'Your session has expired. Please sign in again.';
        break;
      case 403:
        message = 'Access denied: You do not have permission to access or modify this tenant resource.';
        break;
      case 404:
        message = message || 'The requested resource could not be found.';
        break;
      case 500:
        message = 'An internal server error occurred in the BizFlow 360 API.';
        break;
      case 503:
        message = 'The service or database is currently unavailable.';
        break;
    }

    return {
      message,
      statusCode,
      errors: errors.length > 0 ? errors : undefined,
    };
  }

  if (error instanceof Error) {
    return {
      message: error.message,
    };
  }

  return {
    message: 'An unexpected application error occurred.',
  };
}
