import { Link, Outlet } from 'react-router';

/** Mise en page des écrans de gestion : lien d'évitement, en-tête, contenu principal. */
export function AppLayout() {
  return (
    <>
      <a href="#contenu" className="dk-skip-link">
        Aller au contenu
      </a>
      <header className="dk-app-header">
        <Link to="/" className="dk-app-header__brand">
          Dragon&apos;s Keep
        </Link>
        <nav aria-label="Navigation principale">
          <Link to="/">Accueil</Link>
        </nav>
      </header>
      <main id="contenu" tabIndex={-1} className="dk-app-main">
        <Outlet />
      </main>
    </>
  );
}
