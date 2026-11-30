import { createSessionSync, type Audience } from '@dragons-keep/api-client';
import { useEffect, useState } from 'react';
import { useStore } from 'zustand';

import { useConnectionFactory } from './RealtimeProvider';
import { createSessionStore, type SessionState } from './session-store';

/**
 * Connecte la page à une session de jeu et renvoie son état.
 *
 * Une connexion SignalR par vue : la vue MJ et la vue joueurs (seconde fenêtre, télévision)
 * ont chacune la leur, et le serveur leur envoie des projections différentes.
 */
export function useGameSession<A extends Audience>(
  campaignId: string,
  audience: A,
): SessionState<A> {
  const createConnection = useConnectionFactory();
  // Un store par montage de la page : changer de campagne repart d'un état vide
  const [store] = useState(createSessionStore<A>);

  useEffect(() => {
    const { setStatus, setError, applySnapshot, applyEvent } = store.getState();
    const sync = createSessionSync({
      connection: createConnection(),
      campaignId,
      audience,
      onSnapshot: applySnapshot,
      onEvent: applyEvent,
      onStatusChange: setStatus,
      onError: setError,
    });
    void sync.start();
    return () => {
      void sync.stop();
    };
  }, [store, createConnection, campaignId, audience]);

  return useStore(store);
}
