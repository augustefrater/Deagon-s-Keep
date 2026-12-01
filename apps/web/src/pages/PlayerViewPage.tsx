import { Audience } from '@dragons-keep/api-client';
import { useParams } from 'react-router';

import { MapView } from '@/features/map/MapView';
import { ConnectionStatus } from '@/features/session/ConnectionStatus';
import { useGameSession } from '@/features/session/useGameSession';
import { PageHeading } from '@/shared/a11y/PageHeading';

/**
 * Vue joueurs (télévision). Elle demande l'audience `Players` : le serveur ne lui envoie que
 * la projection filtrée. Cette page ne doit jamais importer de type ou de composant réservé
 * au MJ ; le typage de `useGameSession` l'empêche pour les données de session.
 */
export function PlayerViewPage() {
  const { campaignId = '' } = useParams();
  const session = useGameSession(campaignId, Audience.Players);

  return (
    <>
      <div className="dk-row">
        <PageHeading hidden>Vue joueurs</PageHeading>
        <ConnectionStatus status={session.status} />
      </div>
      <MapView tokens={Object.values(session.tokens)} />
    </>
  );
}
