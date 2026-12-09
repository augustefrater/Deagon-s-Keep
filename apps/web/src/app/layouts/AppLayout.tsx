import { Navigate, Outlet, useNavigate } from 'react-router';

import { signOut, useAuth } from '@/features/auth/auth-store';
import { useRedirectTarget } from '@/features/auth/useRedirectTarget';
import { useAnnounce } from '@/shared/a11y/Announcer';

import { paths } from '../paths';
import { AppHeader } from './AppHeader';

/** Mise en page des écrans de gestion : lien d'évitement, en-tête, contenu principal. */
export function AppLayout() {
  const account = useAuth((state) => state.account);
  const navigate = useNavigate();
  const announce = useAnnounce();

  return (
    <>
      <a href="#contenu" className="dk-skip-link">
        Aller au contenu
      </a>
      <AppHeader
        user={account}
        onLogout={() => {
          signOut();
          announce('Vous êtes déconnecté.');
          void navigate(paths.home());
        }}
      />
      <main id="contenu" tabIndex={-1} className="dk-app-main">
        <Outlet />
      </main>
    </>
  );
}

/** Pages réservées aux visiteurs (connexion, inscription) : un joueur connecté est renvoyé. */
export function GuestOnly() {
  const status = useAuth((state) => state.status);
  const target = useRedirectTarget();
  if (status === 'authenticated') return <Navigate to={target} replace />;
  return <Outlet />;
}
