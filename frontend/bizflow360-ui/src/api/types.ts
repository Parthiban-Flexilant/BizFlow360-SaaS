// Common API response and error types aligned with ASP.NET Core backend ApiResponse<T>

export interface ApiResponse<T = unknown> {
  success: boolean;
  data: T | null;
  message: string | null;
  errors: string[] | null;
  timestamp?: string;
}

export interface ApiError {
  message: string;
  statusCode?: number;
  errors?: string[];
  isNetworkError?: boolean;
  isCanceled?: boolean;
}

// User & Organization DTOs
export interface UserInfoDto {
  id: string;
  email: string;
  fullName: string;
  isPlatformAdmin: boolean;
}

export interface OrganizationInfoDto {
  id: string;
  name: string;
  slug: string;
  role: string;
}

export interface OrganizationMembershipDto {
  organizationId: string;
  organizationName: string;
  organizationSlug: string;
  role: string;
}

// Auth Request & Result DTOs
export interface RegisterRequest {
  firstName: string;
  lastName: string;
  email: string;
  password: string;
}

export interface RegisterResult {
  userId: string;
  email: string;
  fullName: string;
  message: string;
}

export interface LoginRequest {
  email: string;
  password: string;
}

export interface LoginResult {
  requiresOrganizationSelection: boolean;
  accessToken: string | null;
  refreshToken: string | null;
  accessTokenExpiresAtUtc: string | null;
  refreshTokenExpiresAtUtc: string | null;
  user: UserInfoDto;
  activeOrganization: OrganizationInfoDto | null;
  availableOrganizations: OrganizationMembershipDto[];
}

export interface SelectOrganizationRequest {
  organizationId: string;
  currentRefreshToken: string;
}

export interface SelectOrganizationResult {
  accessToken: string;
  refreshToken: string;
  accessTokenExpiresAtUtc: string;
  refreshTokenExpiresAtUtc: string;
  user: UserInfoDto;
  selectedOrganization: OrganizationInfoDto;
}

export const BusinessType = {
  AutomotiveRepair: 1,
  AutoDealership: 2,
  Retail: 3,
  Wholesale: 4,
  Manufacturing: 5,
  ProfessionalServices: 6,
  Logistics: 7,
  Education: 8,
  Other: 99,
} as const;

export type BusinessType = (typeof BusinessType)[keyof typeof BusinessType];

export interface OnboardOrganizationRequest {
  name: string;
  slug: string;
  businessType: BusinessType;
  email?: string | null;
  phoneNumber?: string | null;
  taxNumber?: string | null;
  currency?: string;
  timeZone?: string;
}

export interface OnboardOrganizationResult {
  organizationId: string;
  name: string;
  slug: string;
  mainBranchId: string;
  ownerMembershipId: string;
}

export interface RefreshTokenRequest {
  refreshToken: string;
  organizationId?: string | null;
}

export interface RefreshTokenResult {
  accessToken: string;
  refreshToken: string;
  accessTokenExpiresAtUtc: string;
  refreshTokenExpiresAtUtc: string;
}

export interface RevokeTokenRequest {
  refreshToken: string;
}

export interface RevokeTokenResult {
  isSuccess: boolean;
  message: string;
}

// Health checks
export interface HealthComponentCheck {
  component: string;
  status: 'Healthy' | 'Degraded' | 'Unhealthy';
  description?: string;
  durationMs: number;
  error?: string | null;
}

export interface HealthReport {
  status: 'Healthy' | 'Degraded' | 'Unhealthy';
  environment: string;
  totalDurationMs: number;
  timestamp: string;
  checks: HealthComponentCheck[];
}
