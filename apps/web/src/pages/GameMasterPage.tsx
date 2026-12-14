import { Audience } from '@dragons-keep/api-client';
import { useState } from 'react';
import { useParams } from 'react-router';

import { paths } from '@/app/paths';
import { MapView } from '@/features/map/MapView';
import { ConnectionStatus } from '@/features/session/ConnectionStatus';
import { useGameSession } from '@/features/session/useGameSession';
import { TablePanel } from '@/features/table/TablePanel';
import { PageHeading } from '@/shared/a11y/PageHeading';
import { LinkButton } from '@/shared/ui/Button';

export function GameMasterPage() {
  const { campaignId = '' } = useParams();
  const session = useGameSession(campaignId, Audience.GameMaster);
  const tokens = Object.values(session.tokens);
  const [selectedTokenId, setSelectedTokenId] = useState<string | null>(null);

  return (
    <div className="dk-stack">
      <div className="dk-table-toolbar">
        <LinkButton variant="subtle" href={paths.dashboard(campaignId)}>
          <span aria-hidden="true">◀</span>&nbsp;Tableau de bord
        </LinkButton>
        <PageHeading>Vue MJ</PageHeading>
        <ConnectionStatus status={session.status} />
        {/* ADR-005, 7.2 : la vue joueurs s'ouvre depuis la session du MJ, dans une autre fenêtre */}
        <LinkButton
          variant="secondary"
          className="dk-push-end"
          href={paths.playerView(campaignId)}
          target="_blank"
          rel="noopener"
        >
          Ouvrir la vue joueurs (nouvelle fenêtre)
        </LinkButton>
      </div>
      <MapView
        tokens={tokens}
        selectedTokenId={selectedTokenId}
        panel={
          <TablePanel
            tokens={tokens}
            log={session.log}
            selectedTokenId={selectedTokenId}
            onSelectToken={setSelectedTokenId}
          />
        }
      />
    </div>
  );
}
