import type { Audience, ServerEvent, SnapshotFor, SyncStatus } from '@dragons-keep/api-client';
import { createStore } from 'zustand/vanilla';

import { cellLabel } from '@/features/map/grid';

export type TokenFor<A extends Audience> = SnapshotFor<A>['tokens'][number];

/** Entrée du journal de la partie, construite à partir des messages du serveur. */
export interface LogEntry {
  /** Numéro de séquence du message (unique par campagne). */
  id: number;
  /** Heure de réception (ms). */
  at: number;
  text: string;
}

/** Nombre d'entrées gardées dans le journal (les plus récentes). */
export const LOG_LIMIT = 100;

export interface SessionState<A extends Audience> {
  status: SyncStatus;
  /** Journal de la partie, du plus récent au plus ancien. */
  log: LogEntry[];
  /** Pions indexés par identifiant. Pour la vue joueurs, ce sont uniquement les pions visibles. */
  tokens: Record<string, TokenFor<A>>;
  error: string | null;
  setStatus: (status: SyncStatus) => void;
  setError: (error: unknown) => void;
  applySnapshot: (snapshot: SnapshotFor<A>) => void;
  applyEvent: (event: ServerEvent) => void;
}

function errorMessage(error: unknown): string {
  return error instanceof Error ? error.message : 'Erreur inconnue';
}

/**
 * État d'une session de jeu, alimenté uniquement par les messages du serveur.
 *
 * Le paramètre `A` fixe le type des données : une vue joueurs (`Players`) ne manipule que des
 * `TokenView`, sans champ réservé au MJ. Le compilateur empêche ainsi d'afficher côté joueurs
 * une information qui n'existe que dans la projection MJ.
 *
 * Le store ne filtre rien : ce que le serveur envoie est affiché tel quel (ADR-005, 7.1).
 */
export function createSessionStore<A extends Audience>() {
  return createStore<SessionState<A>>()((set) => ({
    status: 'idle',
    tokens: {},
    log: [],
    error: null,

    setStatus: (status) => set(status === 'live' ? { status, error: null } : { status }),

    setError: (error) => set({ error: errorMessage(error) }),

    applySnapshot: (snapshot) =>
      set({
        tokens: Object.fromEntries(snapshot.tokens.map((token) => [token.id, token])),
      }),

    applyEvent: (event) =>
      set((state) => {
        const addToLog = (text: string) =>
          [{ id: event.message.sequence, at: Date.now(), text }, ...state.log].slice(0, LOG_LIMIT);

        switch (event.type) {
          case 'TokenMoved': {
            const token = state.tokens[event.message.tokenId];
            // Un pion inconnu (révélé par le brouillard) arrivera avec son propre message
            if (!token) return state;
            const { x, y } = event.message;
            return {
              tokens: { ...state.tokens, [token.id]: { ...token, x, y } },
              log: addToLog(`${token.name} se déplace en ${cellLabel({ col: x, row: y })}.`),
            };
          }
          case 'TokenRemoved': {
            const token = state.tokens[event.message.tokenId];
            if (!token) return state;
            const tokens = { ...state.tokens };
            delete tokens[token.id];
            return { tokens, log: addToLog(`${token.name} quitte la carte.`) };
          }
        }
      }),
  }));
}

export type SessionStore<A extends Audience> = ReturnType<typeof createSessionStore<A>>;
