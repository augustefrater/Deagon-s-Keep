import { FakeConnection } from '@dragons-keep/api-client/testing';
import { QueryClient, QueryClientProvider } from '@tanstack/react-query';
import { render } from '@testing-library/react';
import { StrictMode } from 'react';
import { createMemoryRouter, RouterProvider } from 'react-router';

import { routes } from '@/app/routes';
import { RealtimeProvider } from '@/features/session/RealtimeProvider';

/**
 * Monte l'application complète (routes réelles) à une URL donnée, avec une fausse connexion
 * SignalR. Renvoie les connexions créées pour simuler les messages du serveur.
 */
export function renderApp(url: string, setupConnection?: (connection: FakeConnection) => void) {
  const connections: FakeConnection[] = [];
  const createConnection = () => {
    const connection = new FakeConnection();
    setupConnection?.(connection);
    connections.push(connection);
    return connection;
  };
  const router = createMemoryRouter(routes, { initialEntries: [url] });
  const queryClient = new QueryClient({ defaultOptions: { queries: { retry: false } } });

  // StrictMode comme dans main.tsx : les effets sont exécutés deux fois au montage
  const utils = render(
    <StrictMode>
      <QueryClientProvider client={queryClient}>
        <RealtimeProvider createConnection={createConnection}>
          <RouterProvider router={router} />
        </RealtimeProvider>
      </QueryClientProvider>
    </StrictMode>,
  );
  return { ...utils, router, connections };
}
