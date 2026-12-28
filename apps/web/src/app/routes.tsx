import type { RouteObject } from 'react-router';

import { ErrorPage } from '@/pages/ErrorPage';
import { HomePage } from '@/pages/HomePage';
import { LoginPage } from '@/pages/LoginPage';
import { NotFoundPage } from '@/pages/NotFoundPage';
import { RegisterPage } from '@/pages/RegisterPage';
import type { RouteHandle } from '@/shared/a11y/useRouteFocus';

import { AppLayout, GuestOnly, RequireAuth } from './layouts/AppLayout';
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
          {
            // Accueil, connexion, inscription : un joueur connecté est envoyé vers ses campagnes
            element: <GuestOnly />,
            children: [
              { index: true, element: <HomePage />, handle: handle('Accueil') },
              { path: 'connexion', element: <LoginPage />, handle: handle('Connexion') },
              { path: 'inscription', element: <RegisterPage />, handle: handle('Inscription') },
            ],
          },
          {
            element: <RequireAuth />,
            children: [
              {
                path: 'campagnes',
                handle: handle('Mes campagnes'),
                lazy: async () => ({
                  Component: (await import('@/pages/CampaignsPage')).CampaignsPage,
                }),
              },
              {
                path: 'campagnes/:campaignId',
                handle: handle('Tableau de bord'),
                lazy: async () => ({
                  Component: (await import('@/pages/dashboard/DashboardPage')).DashboardPage,
                }),
              },
              {
                path: 'campagnes/:campaignId/cartes',
                handle: handle('Cartes'),
                lazy: async () => ({
                  Component: (await import('@/pages/dashboard/MapsPage')).MapsPage,
                }),
              },
              {
                path: 'campagnes/:campaignId/joueurs',
                handle: handle('Joueurs'),
                lazy: async () => ({
                  Component: (await import('@/pages/dashboard/CreaturesPage')).PlayersPage,
                }),
              },
              {
                path: 'campagnes/:campaignId/pnj',
                handle: handle('Personnages non joueurs'),
                lazy: async () => ({
                  Component: (await import('@/pages/dashboard/CreaturesPage')).NpcsPage,
                }),
              },
              {
                path: 'profil',
                handle: handle('Profil'),
                lazy: async () => ({
                  Component: (await import('@/pages/ProfilePage')).ProfilePage,
                }),
              },
              {
                path: 'campagnes/:campaignId/musique',
                handle: handle('Musique'),
                lazy: async () => ({
                  Component: (await import('@/pages/dashboard/MusicPage')).MusicPage,
                }),
              },
            ],
          },
          // Paramètres, FAQ et contact : ouverts aussi aux visiteurs
          {
            path: 'parametres',
            handle: handle('Paramètres'),
            lazy: async () => ({
              Component: (await import('@/pages/SettingsPage')).SettingsPage,
            }),
          },
          {
            path: 'faq',
            handle: handle('Foire aux questions'),
            lazy: async () => ({ Component: (await import('@/pages/FaqPage')).FaqPage }),
          },
          {
            path: 'contact',
            handle: handle('Nous contacter'),
            lazy: async () => ({ Component: (await import('@/pages/ContactPage')).ContactPage }),
          },
          {
            path: 'credits',
            handle: handle('Crédits'),
            lazy: async () => ({ Component: (await import('@/pages/CreditsPage')).CreditsPage }),
          },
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
