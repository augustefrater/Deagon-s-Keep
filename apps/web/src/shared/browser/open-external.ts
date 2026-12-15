/**
 * Ouvre une URL externe (`mailto:`...) dans l'onglet courant. Isolé dans un module pour que
 * les tests le remplacent : jsdom ne sait pas naviguer.
 */
export function openExternal(url: string) {
  window.location.assign(url);
}
