import { useEffect, useRef } from 'react';
import { useLocation, useMatches } from 'react-router';

export interface RouteHandle {
  /** Titre de la page, repris dans l'onglet du navigateur (WCAG 2.4.2). */
  title?: string;
}

export const APP_NAME = "Dragon's Keep";

/**
 * Dans une SPA, changer de page ne recharge rien : le lecteur d'écran n'annonce rien et le
 * focus reste sur le lien cliqué. Ce hook met à jour le titre du document et place le focus
 * sur le titre principal de la nouvelle page (pas au premier chargement).
 */
export function useRouteFocus() {
  const { pathname } = useLocation();
  const matches = useMatches();
  const title = matches
    .map((match) => (match.handle as RouteHandle | undefined)?.title)
    .filter(Boolean)
    .at(-1);

  useEffect(() => {
    document.title = title ? `${title} · ${APP_NAME}` : APP_NAME;
  }, [title]);

  // On compare au chemin précédent plutôt qu'à un drapeau « premier rendu » : en StrictMode,
  // React exécute deux fois les effets au montage, ce qui volait le focus au chargement.
  const previousPathname = useRef(pathname);
  useEffect(() => {
    if (previousPathname.current === pathname) return;
    previousPathname.current = pathname;
    document.querySelector<HTMLElement>('main h1')?.focus();
  }, [pathname]);
}
