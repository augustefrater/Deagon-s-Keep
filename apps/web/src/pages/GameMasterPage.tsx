import { Audience } from '@dragons-keep/api-client';
import { useParams } from 'react-router';

import { paths } from '@/app/paths';
import { MapView } from '@/features/map/MapView';
import { ConnectionStatus } from '@/features/session/ConnectionStatus';
import { useGameSession } from '@/features/session/useGameSession';
import { PageHeading } from '@/shared/a11y/PageHeading';
import { LinkButton } from '@/shared/ui/Button';

export function GameMasterPage() {
  const { campaignId = '' } = useParams();
  const session = useGameSession(campaignId, Audience.GameMaster);

  return (
    <div className="dk-stack">
      <PageHeading>Vue MJ</PageHeading>
      <div className="dk-row">
        <ConnectionStatus status={session.status} />
        {/* ADR-005, 7.2 : la vue joueurs s'ouvre depuis la session du MJ, dans une autre fenêtre */}
        <LinkButton
          variant="secondary"
          href={paths.playerView(campaignId)}
          target="_blank"
          rel="noopener"
        >
          Ouvrir la vue joueurs (nouvelle fenêtre)
        </LinkButton>
      </div>
      <MapView tokens={Object.values(session.tokens)} />
    </div>
  );
}
