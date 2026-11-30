import type { RealtimeConnection } from './connection.ts';
import {
  HubMethod,
  serverMessageNames,
  type Audience,
  type ServerEvent,
  type ServerMessages,
  type SnapshotFor,
} from './contract.ts';

export type SyncStatus =
  'idle' | 'connecting' | 'joining' | 'live' | 'reconnecting' | 'disconnected';

export interface SessionSyncOptions<A extends Audience> {
  connection: RealtimeConnection;
  campaignId: string;
  /** Audience demandée. Le serveur la rétrograde en `Players` si l'utilisateur n'est pas MJ. */
  audience: A;
  onSnapshot: (snapshot: SnapshotFor<A>) => void;
  onEvent: (event: ServerEvent) => void;
  onStatusChange?: (status: SyncStatus) => void;
  onError?: (error: unknown) => void;
}

export interface SessionSync {
  start(): Promise<void>;
  stop(): Promise<void>;
}

/**
 * Rejoint une session de jeu et garde la vue synchronisée (ADR-005, 7.3) :
 *
 * 1. appelle `JoinSession` et reçoit un instantané complet de sa projection ;
 * 2. met en attente les messages reçus pendant ce temps, puis applique ceux qui sont
 *    postérieurs à l'instantané ;
 * 3. ignore tout message dont le numéro de séquence est déjà couvert ;
 * 4. après une reconnexion, rappelle `JoinSession` (les groupes SignalR sont perdus).
 */
export function createSessionSync<A extends Audience>({
  connection,
  campaignId,
  audience,
  onSnapshot,
  onEvent,
  onStatusChange,
  onError,
}: SessionSyncOptions<A>): SessionSync {
  let lastSequence = Number.NEGATIVE_INFINITY;
  let joining = false;
  let stopped = false;
  let pending: ServerEvent[] = [];

  const setStatus = (status: SyncStatus) => onStatusChange?.(status);

  function deliver(event: ServerEvent) {
    if (event.message.sequence <= lastSequence) return;
    lastSequence = event.message.sequence;
    onEvent(event);
  }

  const handlers = serverMessageNames.map((type) => {
    const handler = (message: ServerMessages[typeof type]) => {
      const event = { type, message } as ServerEvent;
      if (joining) pending.push(event);
      else deliver(event);
    };
    return [type, handler] as const;
  });

  async function join() {
    joining = true;
    pending = [];
    setStatus('joining');
    try {
      const snapshot = await connection.invoke<SnapshotFor<A>>(
        HubMethod.JoinSession,
        campaignId,
        audience,
      );
      if (stopped) return;
      lastSequence = snapshot.sequence;
      onSnapshot(snapshot);
      const buffered = pending.sort((a, b) => a.message.sequence - b.message.sequence);
      pending = [];
      joining = false;
      buffered.forEach(deliver);
      setStatus('live');
    } catch (error) {
      joining = false;
      if (stopped) return;
      setStatus('disconnected');
      onError?.(error);
    }
  }

  connection.onreconnecting(() => {
    if (!stopped) setStatus('reconnecting');
  });
  connection.onreconnected(() => {
    if (!stopped) void join();
  });
  connection.onclose((error) => {
    if (stopped) return;
    setStatus('disconnected');
    if (error) onError?.(error);
  });

  return {
    async start() {
      stopped = false;
      handlers.forEach(([type, handler]) => connection.on(type, handler));
      setStatus('connecting');
      try {
        await connection.start();
      } catch (error) {
        // Arrêtée pendant la connexion (démontage, double effet du StrictMode) : silence,
        // sinon une ancienne synchronisation écraserait l'état de la nouvelle
        if (stopped) return;
        setStatus('disconnected');
        onError?.(error);
        return;
      }
      if (stopped) return;
      await join();
    },

    async stop() {
      stopped = true;
      handlers.forEach(([type, handler]) => connection.off(type, handler));
      // Statut publié avant d'attendre : après cet appel, plus rien n'est signalé
      setStatus('idle');
      await connection.stop();
    },
  };
}
