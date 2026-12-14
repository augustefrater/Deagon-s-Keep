import { Link, NavLink } from 'react-router';

import { AccountMenu } from '@/features/account/AccountMenu';
import { LinkButton } from '@/shared/ui/Button';
import { Logo } from '@/shared/ui/Logo';

import { paths } from '../paths';

export interface HeaderUser {
  displayName: string;
}

export interface AppHeaderProps {
  /** `null` pour un visiteur : l'en-tête propose alors l'inscription et la connexion. */
  user: HeaderUser | null;
  /** Obligatoire dès que `user` est renseigné : le menu du compte propose la déconnexion. */
  onLogout?: () => void;
}

const navLinkClass = ({ isActive }: { isActive: boolean }) =>
  isActive ? 'dk-nav-link dk-nav-link--active' : 'dk-nav-link';

/**
 * En-tête de la maquette Figma, dans ses deux états. Les liens de navigation portent
 * `aria-current="page"` (posé par NavLink) en plus de leur style actif (WCAG 1.4.1).
 */
export function AppHeader({ user, onLogout }: AppHeaderProps) {
  return (
    <header className="dk-app-header">
      <Link to={paths.home()} className="dk-app-header__brand">
        <Logo size={3} />
        <span className="dk-app-header__name">Dragon&apos;s Keep</span>
      </Link>

      {user && (
        <nav aria-label="Navigation principale" className="dk-app-header__nav">
          <NavLink to={paths.campaigns()} className={navLinkClass}>
            Campagnes
          </NavLink>
          <NavLink to={paths.characters()} className={navLinkClass}>
            Personnages
          </NavLink>
        </nav>
      )}

      <div className="dk-app-header__account">
        {user ? (
          <AccountMenu displayName={user.displayName} onLogout={() => onLogout?.()} />
        ) : (
          <>
            <LinkButton variant="subtle" href={paths.register()}>
              Inscription
            </LinkButton>
            <LinkButton variant="secondary" href={paths.login()}>
              Connexion
            </LinkButton>
          </>
        )}
      </div>
    </header>
  );
}
