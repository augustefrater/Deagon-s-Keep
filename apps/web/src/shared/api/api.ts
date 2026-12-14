import { createApiClient } from '@dragons-keep/api-client';

import { config } from '@/app/config';
import { getAccessToken } from '@/features/auth/auth-store';

/**
 * Client REST unique de l'application. Les données serveur passent par TanStack Query.
 * Le jeton de l'utilisateur connecté est ajouté (et renouvelé) automatiquement.
 */
export const api = createApiClient({ baseUrl: config.apiBaseUrl, getAccessToken });
