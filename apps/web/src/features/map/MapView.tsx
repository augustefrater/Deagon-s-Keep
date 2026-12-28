import { lazy, Suspense, type ReactNode } from 'react';

import cascadeUrl from '@/assets/maps/cascade.webp';

import type { GridSpec } from './grid';
import type { MapToken } from './map-types';
import { MapTextView } from './MapTextView';

const MapCanvas = lazy(() => import('./MapCanvas'));

const DEFAULT_GRID: GridSpec = { kind: 'square', cellSize: 48 };

export interface MapViewProps {
  tokens: MapToken[];
  grid?: GridSpec;
  columns?: number;
  rows?: number;
  /**
   * Image de fond, étirée sur toute la grille (carrée). Carte de démonstration par défaut, en
   * attendant que le serveur envoie la carte de la scène.
   */
  backgroundUrl?: string;
  /** Pion mis en évidence sur la carte. */
  selectedTokenId?: string | null;
  /**
   * Panneau à côté de la carte. Par défaut, la vue textuelle des pions. Un autre panneau doit
   * lui aussi donner la liste complète des pions et de leurs cases (équivalent du canvas).
   */
  panel?: ReactNode;
}

/** Carte complète : canvas PixiJS et vue textuelle, alimentés par le même état. */
export function MapView({
  tokens,
  grid = DEFAULT_GRID,
  columns = 20,
  rows = 15,
  backgroundUrl = cascadeUrl,
  selectedTokenId = null,
  panel,
}: MapViewProps) {
  return (
    <div className="dk-map-layout">
      <Suspense fallback={<p className="dk-map-canvas">Chargement de la carte…</p>}>
        <MapCanvas
          grid={grid}
          columns={columns}
          rows={rows}
          backgroundUrl={backgroundUrl}
          tokens={tokens}
          selectedTokenId={selectedTokenId}
        />
      </Suspense>
      {panel ?? <MapTextView tokens={tokens} />}
    </div>
  );
}
