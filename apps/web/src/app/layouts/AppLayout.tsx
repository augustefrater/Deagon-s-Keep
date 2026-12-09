import { Outlet } from 'react-router';

import { AppHeader } from './AppHeader';

/** Mise en page des écrans de gestion : lien d'évitement, en-tête, contenu principal. */
export function AppLayout() {
  return (
    <>
      <a href="#contenu" className="dk-skip-link">
        Aller au contenu
      </a>
      {/* L'état connecté arrivera avec l'authentification (lot 2) */}
      <AppHeader user={null} />
      <main id="contenu" tabIndex={-1} className="dk-app-main">
        <Outlet />
      </main>
    </>
  );
}
