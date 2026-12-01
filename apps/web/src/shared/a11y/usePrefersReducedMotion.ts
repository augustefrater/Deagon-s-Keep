import { useSyncExternalStore } from 'react';

const QUERY = '(prefers-reduced-motion: reduce)';

function subscribe(onChange: () => void) {
  const media = window.matchMedia(QUERY);
  media.addEventListener('change', onChange);
  return () => media.removeEventListener('change', onChange);
}

/**
 * Vrai si l'utilisateur demande moins d'animations (WCAG 2.3.3).
 * La feuille CSS globale coupe déjà les transitions ; ce hook sert aux animations écrites
 * en JavaScript (canvas PixiJS, dés animés), que le CSS n'atteint pas.
 */
export function usePrefersReducedMotion(): boolean {
  return useSyncExternalStore(
    subscribe,
    () => window.matchMedia(QUERY).matches,
    () => false,
  );
}
