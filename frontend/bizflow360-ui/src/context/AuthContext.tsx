import React, { createContext, useContext, useState, useEffect, useCallback, type ReactNode } from 'react';
import { runSessionMutation, tokenStorage, waitForPendingRefresh } from '../api/apiClient';
import { authService } from '../api/services/authService';
import { organizationService } from '../api/services/organizationService';
import type {
  LoginRequest,
  LoginResult,
  OnboardOrganizationRequest,
  OnboardOrganizationResult,
  OrganizationInfoDto,
  OrganizationMembershipDto,
  RegisterRequest,
  RegisterResult,
  SelectOrganizationResult,
  UserInfoDto,
} from '../api/types';

export interface AuthContextType {
  user: UserInfoDto | null;
  activeOrganization: OrganizationInfoDto | null;
  availableOrganizations: OrganizationMembershipDto[];
  organizationsVersion: number;
  requiresOrgSelection: boolean;
  isAuthenticated: boolean;
  isInitializing: boolean;
  isLoading: boolean;
  isOrgSelectorOpen: boolean;
  isOrgOnboardingOpen: boolean;
  login: (credentials: LoginRequest) => Promise<LoginResult>;
  register: (payload: RegisterRequest) => Promise<RegisterResult>;
  selectOrganization: (organizationId: string) => Promise<SelectOrganizationResult>;
  onboardOrganization: (payload: OnboardOrganizationRequest) => Promise<OnboardOrganizationResult>;
  logout: () => Promise<void>;
  openOrgSelector: () => void;
  closeOrgSelector: () => void;
  openOrgOnboarding: () => void;
  closeOrgOnboarding: () => void;
  refreshAvailableOrganizations: () => Promise<void>;
}

const AuthContext = createContext<AuthContextType | undefined>(undefined);

export const AuthProvider: React.FC<{ children: ReactNode }> = ({ children }) => {
  const [user, setUser] = useState<UserInfoDto | null>(null);
  const [activeOrganization, setActiveOrganization] = useState<OrganizationInfoDto | null>(null);
  const [availableOrganizations, setAvailableOrganizations] = useState<OrganizationMembershipDto[]>([]);
  const [organizationsVersion, setOrganizationsVersion] = useState<number>(0);
  const [requiresOrgSelection, setRequiresOrgSelection] = useState<boolean>(false);
  const [isInitializing] = useState<boolean>(false);
  const [isLoading, setIsLoading] = useState<boolean>(false);
  const [isOrgSelectorOpen, setIsOrgSelectorOpen] = useState<boolean>(false);
  const [isOrgOnboardingOpen, setIsOrgOnboardingOpen] = useState<boolean>(false);

  const clearAuthState = useCallback(() => {
    tokenStorage.clearTokens();
    setUser(null);
    setActiveOrganization(null);
    setAvailableOrganizations([]);
    setOrganizationsVersion((v) => v + 1);
    setRequiresOrgSelection(false);
    setIsOrgSelectorOpen(false);
    setIsOrgOnboardingOpen(false);
  }, []);

  // Subscribe to session expiration events triggered by token refresh failures or 401s
  useEffect(() => {
    const unsubscribe = tokenStorage.onSessionExpired(() => {
      clearAuthState();
    });
    return unsubscribe;
  }, [clearAuthState]);

  const login = async (credentials: LoginRequest): Promise<LoginResult> => {
    setIsLoading(true);
    try {
      const response = await authService.login(credentials);
      if (!response.success || !response.data) {
        throw new Error(response.message || 'Login failed.');
      }

      const result = response.data;

      // Store issued tokens in memory
      tokenStorage.setTokens({
        accessToken: result.accessToken,
        refreshToken: result.refreshToken,
        activeOrganizationId: result.activeOrganization?.id ?? null,
      });

      const nextOrgs = result.availableOrganizations || [];
      setUser(result.user);
      setActiveOrganization(result.activeOrganization);
      setAvailableOrganizations(nextOrgs);
      if (nextOrgs.length > 0) {
        setOrganizationsVersion((v) => v + 1);
      }
      setRequiresOrgSelection(result.requiresOrganizationSelection);

      // Handle multi-tenant branching logic
      if (result.requiresOrganizationSelection) {
        setIsOrgSelectorOpen(true);
      } else if (result.availableOrganizations.length === 0) {
        // Zero organizations: prompt user to onboard first organization
        setIsOrgOnboardingOpen(true);
      }

      return result;
    } finally {
      setIsLoading(false);
    }
  };

  const register = async (payload: RegisterRequest): Promise<RegisterResult> => {
    setIsLoading(true);
    try {
      const response = await authService.register(payload);
      if (!response.success || !response.data) {
        throw new Error(response.message || 'Registration failed.');
      }
      return response.data;
    } finally {
      setIsLoading(false);
    }
  };

  const selectOrganization = async (organizationId: string): Promise<SelectOrganizationResult> => {
    return runSessionMutation(async () => {
      setIsLoading(true);
      try {
        await waitForPendingRefresh();
        const currentRefreshToken = tokenStorage.getRefreshToken();
        if (!currentRefreshToken) {
          clearAuthState();
          throw new Error('Authentication session is missing. Please log in again.');
        }

        const response = await authService.selectOrganization({
          organizationId,
          currentRefreshToken,
        });
        if (!response.success || !response.data) {
          throw new Error(response.message || 'Organization selection failed.');
        }

        const result = response.data;

        // Replace in-memory tokens only after server confirms the organization switch
        tokenStorage.setTokens({
          accessToken: result.accessToken,
          refreshToken: result.refreshToken,
          activeOrganizationId: result.selectedOrganization.id,
        });

        setUser(result.user);
        setActiveOrganization(result.selectedOrganization);
        setRequiresOrgSelection(false);
        setIsOrgSelectorOpen(false);

        return result;
      } finally {
        setIsLoading(false);
      }
    });
  };

  const refreshAvailableOrganizations = async (): Promise<void> => {
    try {
      const response = await organizationService.getUserOrganizations();
      if (response.success && response.data) {
        setAvailableOrganizations(response.data);
        setOrganizationsVersion((v) => v + 1);
      }
    } catch (err) {
      console.warn('Failed to refresh user organizations:', err);
    }
  };

  const onboardOrganization = async (
    payload: OnboardOrganizationRequest
  ): Promise<OnboardOrganizationResult> => {
    setIsLoading(true);
    try {
      const response = await authService.onboardOrganization(payload);
      if (!response.success || !response.data) {
        throw new Error(response.message || 'Organization onboarding failed.');
      }

      const result = response.data;
      setIsOrgOnboardingOpen(false);

      // Automatically scope into newly created organization
      await selectOrganization(result.organizationId);
      await refreshAvailableOrganizations();

      return result;
    } finally {
      setIsLoading(false);
    }
  };

  const logout = async (): Promise<void> => {
    return runSessionMutation(async () => {
      setIsLoading(true);
      try {
        await waitForPendingRefresh();
        const refreshToken = tokenStorage.getRefreshToken();
        if (refreshToken) {
          try {
            await authService.logout({ refreshToken });
          } catch (err) {
            console.warn('Logout revocation API call encountered an error:', err);
          }
        }
      } finally {
        clearAuthState();
        setIsLoading(false);
      }
    });
  };

  const openOrgSelector = () => setIsOrgSelectorOpen(true);
  const closeOrgSelector = () => setIsOrgSelectorOpen(false);
  const openOrgOnboarding = () => setIsOrgOnboardingOpen(true);
  const closeOrgOnboarding = () => setIsOrgOnboardingOpen(false);

  const value: AuthContextType = {
    user,
    activeOrganization,
    availableOrganizations,
    organizationsVersion,
    requiresOrgSelection,
    isAuthenticated: Boolean(user && tokenStorage.getAccessToken()),
    isInitializing,
    isLoading,
    isOrgSelectorOpen,
    isOrgOnboardingOpen,
    login,
    register,
    selectOrganization,
    onboardOrganization,
    logout,
    openOrgSelector,
    closeOrgSelector,
    openOrgOnboarding,
    closeOrgOnboarding,
    refreshAvailableOrganizations,
  };

  return <AuthContext.Provider value={value}>{children}</AuthContext.Provider>;
};

export const useAuth = (): AuthContextType => {
  const context = useContext(AuthContext);
  if (!context) {
    throw new Error('useAuth must be used within an AuthProvider');
  }
  return context;
};
