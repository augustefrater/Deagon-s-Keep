import {
  ApiError,
  createApiClient,
  createAuthApi,
  type AccessTokenResponse,
  type Account,
  type RegisterRequest,
} from '@dragons-keep/api-client';
import { createStore, useStore } from 'zustand';

import { config } from '@/app/config';

import { tokenStorage } from './token-storage';

/** Marge avant expiration : on renouvelle le jeton d'accès un peu avant qu'il expire. */
const REFRESH_MARGIN_MS = 30_000;

export type AuthStatus = 'unknown' | 'anonymous' | 'authenticated';

interface AuthState {
  /** `unknown` le temps de restaurer la session au chargement. */
  status: AuthStatus;
  account: Account | null;
  accessToken: string | null;
  /** Horodatage (ms) d'expiration du jeton d'accès. */
  expiresAt: number;
}

const initialState: AuthState = {
  status: 'unknown',
  account: null,
  accessToken: null,
  expiresAt: 0,
};

export const authStore = createStore<AuthState>(() => initialState);

/** Client anonyme : les routes d'authentification ne demandent pas de jeton. */
const authApi = createAuthApi(createApiClient({ baseUrl: config.apiBaseUrl }));

async function openSession(tokens: AccessTokenResponse) {
  const account = await authApi.getAccount(tokens.accessToken);
  authStore.setState({
    status: 'authenticated',
    account,
    accessToken: tokens.accessToken,
    expiresAt: Date.now() + tokens.expiresIn * 1000,
  });
}

function closeSession() {
  tokenStorage.clear();
  authStore.setState({ ...initialState, status: 'anonymous' });
}

/** Un seul renouvellement à la fois, même si plusieurs requêtes partent en même temps. */
let pendingRefresh: Promise<string | undefined> | null = null;

async function refresh(): Promise<string | undefined> {
  const refreshToken = tokenStorage.read();
  if (!refreshToken) {
    closeSession();
    return undefined;
  }
  try {
    const tokens = await authApi.refresh(refreshToken);
    tokenStorage.replace(tokens.refreshToken);
    await openSession(tokens);
    return tokens.accessToken;
  } catch (error) {
    // Jeton refusé (expiré, mot de passe changé...) : on repart déconnecté.
    // Une panne réseau ou serveur n'efface pas la session conservée.
    if (error instanceof ApiError && error.status === 401) closeSession();
    else authStore.setState({ ...initialState, status: 'anonymous' });
    return undefined;
  }
}

function refreshOnce() {
  pendingRefresh ??= refresh().finally(() => {
    pendingRefresh = null;
  });
  return pendingRefresh;
}

/**
 * Jeton d'accès valide pour le client REST, renouvelé s'il expire bientôt.
 * `undefined` pour un visiteur.
 */
export async function getAccessToken(): Promise<string | undefined> {
  const { accessToken, expiresAt, status } = authStore.getState();
  if (accessToken && Date.now() < expiresAt - REFRESH_MARGIN_MS) return accessToken;
  if (status === 'anonymous') return undefined;
  return refreshOnce();
}

/** Au chargement : reprend la session si un jeton de renouvellement est conservé. */
export async function restoreSession() {
  if (!tokenStorage.read()) {
    authStore.setState({ ...initialState, status: 'anonymous' });
    return;
  }
  await refreshOnce();
}

export async function signIn(email: string, password: string, remember: boolean) {
  const tokens = await authApi.login({ email, password });
  tokenStorage.write(tokens.refreshToken, remember);
  await openSession(tokens);
}

export async function register(request: RegisterRequest, remember: boolean) {
  await authApi.register(request);
  await signIn(request.email, request.password, remember);
}

/**
 * Déconnexion locale : le serveur n'a pas (encore) de route pour révoquer un jeton, qui
 * expire de lui-même (15 min pour l'accès).
 */
export function signOut() {
  closeSession();
}

export function useAuth<T>(selector: (state: AuthState) => T): T {
  return useStore(authStore, selector);
}

/** Réinitialise le module entre deux tests. */
export function resetAuthForTests() {
  pendingRefresh = null;
  tokenStorage.clear();
  authStore.setState(initialState, true);
}
