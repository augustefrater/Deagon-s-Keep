import { createApiClient } from '@dragons-keep/api-client';

import { config } from '@/app/config';

/** Client REST unique de l'application. Les données serveur passent par TanStack Query. */
export const api = createApiClient({ baseUrl: config.apiBaseUrl });
