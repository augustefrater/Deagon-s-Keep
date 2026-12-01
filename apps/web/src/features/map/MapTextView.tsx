import { useId } from 'react';

import { cellLabel } from './grid';
import type { MapToken } from './map-types';

const collator = new Intl.Collator('fr', { numeric: true });

/**
 * Vue textuelle de la carte (WCAG, ADR-003 et ADR-004) : le canvas est opaque aux lecteurs
 * d'écran, cette liste en DOM est générée depuis le même état et doit rester complète.
 */
export function MapTextView({ tokens }: { tokens: MapToken[] }) {
  const headingId = useId();
  const sorted = [...tokens].sort((a, b) => collator.compare(a.name, b.name));

  return (
    <section aria-labelledby={headingId} className="dk-panel">
      <h2 id={headingId}>Pions sur la carte</h2>
      {sorted.length === 0 ? (
        <p>Aucun pion visible.</p>
      ) : (
        <ul>
          {sorted.map((token) => (
            <li key={token.id}>
              {token.name}, case {cellLabel({ col: token.x, row: token.y })}
              {token.hiddenFromPlayers ? ' (caché aux joueurs)' : null}
            </li>
          ))}
        </ul>
      )}
    </section>
  );
}
