const KEY = 'dk.refreshToken';

/**
 * Conservation du jeton de renouvellement entre deux chargements de page.
 *
 * « Rester connecté » : localStorage (survit à la fermeture du navigateur). Sinon
 * sessionStorage (oublié à la fermeture de l'onglet). Le jeton d'accès, lui, ne quitte
 * jamais la mémoire. Toute faille XSS exposerait ces jetons : aucun HTML non maîtrisé ne
 * doit être injecté dans la page (pas de dangerouslySetInnerHTML sur du contenu utilisateur).
 */
export const tokenStorage = {
  read(): string | null {
    return sessionStorage.getItem(KEY) ?? localStorage.getItem(KEY);
  },
  write(refreshToken: string, persist: boolean) {
    this.clear();
    (persist ? localStorage : sessionStorage).setItem(KEY, refreshToken);
  },
  /** Remplace le jeton en gardant le même lieu de stockage (renouvellement). */
  replace(refreshToken: string) {
    const persist = localStorage.getItem(KEY) !== null;
    this.write(refreshToken, persist);
  },
  clear() {
    sessionStorage.removeItem(KEY);
    localStorage.removeItem(KEY);
  },
};
