import { RouterProvider as AriaRouterProvider } from 'react-aria-components';
import { Outlet, useHref, useNavigate, type NavigateOptions } from 'react-router';

import { AnnouncerProvider } from '@/shared/a11y/Announcer';
import { useRouteFocus } from '@/shared/a11y/useRouteFocus';

declare module 'react-aria-components' {
  interface RouterConfig {
    routerOptions: NavigateOptions;
  }
}

/** Racine de toutes les routes : régions aria-live, titre et focus à chaque navigation. */
export function RootLayout() {
  const navigate = useNavigate();
  useRouteFocus();

  return (
    // Les liens React Aria naviguent dans la SPA au lieu de recharger la page
    <AriaRouterProvider navigate={(to, options) => void navigate(to, options)} useHref={useHref}>
      <AnnouncerProvider>
        <Outlet />
      </AnnouncerProvider>
    </AriaRouterProvider>
  );
}
