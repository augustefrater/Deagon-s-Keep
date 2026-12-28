import { Link, Navigate, Outlet, useLocation, useNavigate } from 'react-router';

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
      <footer className="dk-app-footer">
        <Link to={paths.credits()}>Crédits des images et des icônes</Link>
      </footer>
    </>
  );
}

/** Pages réservées aux visiteurs (accueil, connexion, inscription) : un joueur connecté est renvoyé. */
export function GuestOnly() {
  const status = useAuth((state) => state.status);
  const target = useRedirectTarget();
  if (status === 'authenticated') return <Navigate to={target} replace />;
  return <Outlet />;
}

/**
 * Pages réservées aux joueurs connectés : un visiteur est envoyé vers la connexion, puis
 * ramené ici. Rien n'est affiché tant que la session est en cours de restauration.
 */
export function RequireAuth() {
  const status = useAuth((state) => state.status);
  const location = useLocation();
  if (status === 'unknown') return null;
  if (status === 'anonymous') {
    return <Navigate to={paths.login()} replace state={{ from: location.pathname }} />;
  }
  return <Outlet />;
}
