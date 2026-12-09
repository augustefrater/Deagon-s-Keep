import { useState } from 'react';
import type { Key } from 'react-aria-components';

import { cellLabel } from '@/features/map/grid';

import type { MapToken } from '@/features/map/map-types';
import type { LogEntry } from '@/features/session/session-store';
import { Tab, TabList, TabPanel, Tabs } from '@/shared/ui/Tabs';

import { SessionLog } from './SessionLog';
import { TokenPicker } from './TokenPicker';

export interface TablePanelProps {
  tokens: MapToken[];
  log: LogEntry[];
  selectedTokenId: string | null;
  onSelectToken: (id: string | null) => void;
}

/** Panneau latéral de la table (maquette : onglets Logs, Tokens, Actions). */
export function TablePanel({ tokens, log, selectedTokenId, onSelectToken }: TablePanelProps) {
  const [tab, setTab] = useState<Key>('pions');
  const selected = tokens.find((token) => token.id === selectedTokenId);

  return (
    <section aria-label="Panneau de la table" className="dk-table-panel">
      <Tabs selectedKey={tab} onSelectionChange={setTab}>
        <TabList aria-label="Panneau de la table">
          <Tab id="journal">Journal</Tab>
          <Tab id="pions">Pions</Tab>
          <Tab id="actions">Actions</Tab>
        </TabList>
        <TabPanel id="journal">
          <SessionLog entries={log} />
        </TabPanel>
        <TabPanel id="pions">
          <TokenPicker tokens={tokens} selectedId={selectedTokenId} onSelect={onSelectToken} />
        </TabPanel>
        <TabPanel id="actions">
          {selected ? (
            <div className="dk-stack">
              <h2 className="dk-table-panel__title">{selected.name}</h2>
              <dl className="dk-details">
                <dt>Position</dt>
                <dd>Case {cellLabel({ col: selected.x, row: selected.y })}</dd>
                {selected.hiddenFromPlayers !== undefined && (
                  <>
                    <dt>Visibilité</dt>
                    <dd>
                      {selected.hiddenFromPlayers ? 'Caché aux joueurs' : 'Visible par les joueurs'}
                    </dd>
                  </>
                )}
              </dl>
            </div>
          ) : (
            <p>Choisissez un pion dans l’onglet Pions pour agir dessus.</p>
          )}
        </TabPanel>
      </Tabs>
    </section>
  );
}
