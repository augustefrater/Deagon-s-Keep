import { useSyncExternalStore } from 'react';

import { usePreference } from '@/features/preferences/preferences-store';

const QUERY = '(prefers-reduced-motion: reduce)';

function subscribe(onChange: () => void) {
  const media = window.matchMedia(QUERY);
  media.addEventListener('change', onChange);
  return () => media.removeEventListener('change', onChange);
}

/** Vrai si le système d'exploitation demande moins d'animations. */
export function useSystemPrefersReducedMotion(): boolean {
  return useSyncExternalStore(
    subscribe,
    () => window.matchMedia(QUERY).matches,
    () => false,
  );
}

/**
 * Vrai si l'utilisateur demande moins d'animations (WCAG 2.3.3), dans son système ou dans
 * les Paramètres de l'application. La feuille CSS globale coupe déjà les transitions ; ce
 * hook sert aux animations écrites en JavaScript (canvas PixiJS, dés animés).
 */
export function usePrefersReducedMotion(): boolean {
  const system = useSystemPrefersReducedMotion();
  const inApp = usePreference('reduceMotion');
  return system || inApp;
}
