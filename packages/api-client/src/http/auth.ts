import type { ApiClient } from './api-client.ts';

/** Réponse du gestionnaire BearerToken d'ASP.NET Identity (`/api/auth/login` et `/refresh`). */
export interface AccessTokenResponse {
  tokenType: 'Bearer';
  accessToken: string;
  /** Durée de validité du jeton d'accès, en secondes. */
  expiresIn: number;
  refreshToken: string;
}

export interface Account {
  id: string;
  email: string;
  displayName: string;
}

export interface RegisterRequest {
  email: string;
  password: string;
  displayName: string;
}

export interface LoginRequest {
  email: string;
  password: string;
}

/** Longueur maximale du nom affiché (`AppUser.DisplayNameMaxLength` côté serveur). */
export const DISPLAY_NAME_MAX_LENGTH = 50;
/** Longueur minimale du mot de passe (`Password.RequiredLength` côté serveur). */
export const PASSWORD_MIN_LENGTH = 8;

/**
 * Routes d'authentification et de compte. `register`, `login` et `refresh` sont publiques ;
 * `getAccount` exige un jeton, passé explicitement ou fourni par le client (`getAccessToken`).
 */
export function createAuthApi(api: ApiClient) {
  return {
    register: (request: RegisterRequest) => api.post<Account>('/api/auth/register', request),
    login: (request: LoginRequest) => api.post<AccessTokenResponse>('/api/auth/login', request),
    refresh: (refreshToken: string) =>
      api.post<AccessTokenResponse>('/api/auth/refresh', { refreshToken }),
    getAccount: (accessToken?: string) =>
      api.get<Account>(
        '/api/account',
        accessToken ? { headers: { Authorization: `Bearer ${accessToken}` } } : undefined,
      ),
  };
}

export type AuthApi = ReturnType<typeof createAuthApi>;
