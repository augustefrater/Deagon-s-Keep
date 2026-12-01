import { lazy, Suspense } from 'react';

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
}

/** Carte complète : canvas PixiJS et vue textuelle, alimentés par le même état. */
export function MapView({ tokens, grid = DEFAULT_GRID, columns = 20, rows = 15 }: MapViewProps) {
  return (
    <div className="dk-map-layout">
      <Suspense fallback={<p className="dk-map-canvas">Chargement de la carte…</p>}>
        <MapCanvas grid={grid} columns={columns} rows={rows} tokens={tokens} />
      </Suspense>
      <MapTextView tokens={tokens} />
    </div>
  );
}
