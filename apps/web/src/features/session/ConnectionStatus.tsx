import type { SyncStatus } from '@dragons-keep/api-client';

const labels: Record<SyncStatus, string> = {
  idle: 'Hors ligne',
  connecting: 'Connexion…',
  joining: 'Synchronisation…',
  live: 'En direct',
  reconnecting: 'Connexion perdue, reconnexion…',
  // Le détail technique (en anglais, côté SignalR) reste dans le store et la console
  disconnected: 'Déconnecté du serveur de jeu. Rechargez la page pour réessayer.',
};

/**
 * Indicateur d'état de la synchronisation (ADR-005 : « indicateur reconnexion » sur la vue
 * joueurs). `role="status"` fait annoncer chaque changement par les lecteurs d'écran.
 * L'état n'est pas porté par la seule couleur (WCAG 1.4.1) : le texte le dit toujours.
 */
export function ConnectionStatus({ status }: { status: SyncStatus }) {
  const variant =
    status === 'live'
      ? 'live'
      : status === 'disconnected' || status === 'reconnecting'
        ? 'problem'
        : '';
  return (
    <p role="status" className={`dk-status ${variant ? `dk-status--${variant}` : ''}`}>
      <span className="dk-status__dot" aria-hidden="true" />
      {labels[status]}
    </p>
  );
}
