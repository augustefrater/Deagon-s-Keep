import type { RouteObject } from 'react-router';

import { ErrorPage } from '@/pages/ErrorPage';
import { HomePage } from '@/pages/HomePage';
import { NotFoundPage } from '@/pages/NotFoundPage';
import type { RouteHandle } from '@/shared/a11y/useRouteFocus';

import { AppLayout } from './layouts/AppLayout';
import { RootLayout } from './layouts/RootLayout';
import { TableLayout } from './layouts/TableLayout';

const handle = (title: string): RouteHandle => ({ title });

/**
 * Table des routes. Exportée seule pour que les tests la montent avec `createMemoryRouter`.
 * Les pages lourdes (carte PixiJS) sont chargées à la demande avec `lazy`.
 */
export const routes: RouteObject[] = [
  {
    element: <RootLayout />,
    errorElement: <ErrorPage />,
    children: [
      {
        element: <AppLayout />,
        children: [
          { index: true, element: <HomePage />, handle: handle('Accueil') },
          {
            path: 'campagnes/:campaignId/mj',
            handle: handle('Vue MJ'),
            lazy: async () => ({
              Component: (await import('@/pages/GameMasterPage')).GameMasterPage,
            }),
          },
          { path: '*', element: <NotFoundPage />, handle: handle('Page introuvable') },
        ],
      },
      {
        element: <TableLayout />,
        children: [
          {
            path: 'campagnes/:campaignId/table',
            handle: handle('Vue joueurs'),
            lazy: async () => ({
              Component: (await import('@/pages/PlayerViewPage')).PlayerViewPage,
            }),
          },
        ],
      },
    ],
  },
];
