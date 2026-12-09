import { ListBox, ListBoxItem } from 'react-aria-components';

import type { MapToken } from '@/features/map/map-types';

import { describeToken } from './describe-token';

const collator = new Intl.Collator('fr', { numeric: true });

export interface TokenPickerProps {
  tokens: MapToken[];
  selectedId: string | null;
  onSelect: (id: string | null) => void;
}

/**
 * Liste des pions (maquette : onglet « Tokens »), et équivalent textuel complet de la carte
 * (ADR-003). Un pion choisi ici est mis en évidence sur la carte et détaillé dans « Actions ».
 */
export function TokenPicker({ tokens, selectedId, onSelect }: TokenPickerProps) {
  const sorted = tokens.toSorted((a, b) => collator.compare(a.name, b.name));

  return (
    <ListBox
      aria-label="Pions sur la carte"
      className="dk-token-list"
      selectionMode="single"
      selectedKeys={selectedId ? [selectedId] : []}
      onSelectionChange={(keys) => {
        const [key] = keys === 'all' ? [] : [...keys];
        onSelect(key === undefined ? null : String(key));
      }}
      renderEmptyState={() => <p className="dk-token-list__empty">Aucun pion visible.</p>}
    >
      {sorted.map((token) => (
        <ListBoxItem
          key={token.id}
          id={token.id}
          textValue={describeToken(token)}
          className="dk-token-list__item"
        >
          <span
            aria-hidden="true"
            className={
              token.hiddenFromPlayers
                ? 'dk-token-list__dot dk-token-list__dot--hidden'
                : 'dk-token-list__dot'
            }
          />
          {describeToken(token)}
        </ListBoxItem>
      ))}
    </ListBox>
  );
}
