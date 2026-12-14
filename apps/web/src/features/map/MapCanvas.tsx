import { color } from '@dragons-keep/design-tokens';
import { Application, extend } from '@pixi/react';
import { Container, Graphics } from 'pixi.js';
import { useCallback, useRef } from 'react';

import { cellToPixel, type GridSpec } from './grid';
import type { MapToken } from './map-types';

// @pixi/react 8 n'enregistre que les classes PixiJS utilisées (bundle plus léger)
extend({ Container, Graphics });

export interface MapCanvasProps {
  grid: GridSpec;
  columns: number;
  rows: number;
  tokens: MapToken[];
  selectedTokenId?: string | null;
}

function hexCorners(cx: number, cy: number, size: number): number[] {
  return Array.from({ length: 6 }, (_, i) => {
    const angle = (Math.PI / 180) * (60 * i - 30);
    return [cx + size * Math.cos(angle), cy + size * Math.sin(angle)];
  }).flat();
}

/**
 * Rendu PixiJS de la carte (ADR-004). La scène est une projection de l'état reçu en props :
 * aucune donnée n'est stockée ici, et aucune logique de jeu n'y est écrite.
 *
 * Chargé à la demande (React.lazy) : PixiJS n'alourdit pas les pages sans carte.
 * Calques prévus : fond, décor, murs et portes, pions, gabarits ; le calque MJ n'existe pas
 * dans la vue joueurs, car le serveur ne l'envoie jamais.
 */
export default function MapCanvas({
  grid,
  columns,
  rows,
  tokens,
  selectedTokenId = null,
}: MapCanvasProps) {
  const containerRef = useRef<HTMLDivElement>(null);

  const drawGrid = useCallback(
    (g: Graphics) => {
      g.clear();
      for (let col = 0; col < columns; col++) {
        for (let row = 0; row < rows; row++) {
          const { x, y } = cellToPixel(grid, { col, row });
          if (grid.kind === 'square') {
            const half = grid.cellSize / 2;
            g.rect(x - half, y - half, grid.cellSize, grid.cellSize);
          } else {
            g.poly(hexCorners(x, y, grid.cellSize));
          }
        }
      }
      g.stroke({ width: 1, color: color.border.subtle });
    },
    [grid, columns, rows],
  );

  const drawTokens = useCallback(
    (g: Graphics) => {
      g.clear();
      const radius = grid.cellSize * 0.4;
      for (const token of tokens) {
        const { x, y } = cellToPixel(grid, { col: token.x, row: token.y });
        g.circle(x, y, radius).fill({
          color: color.accent.default,
          alpha: token.hiddenFromPlayers ? 0.45 : 1,
        });
        g.circle(x, y, radius).stroke({ width: 2, color: color.text.onAccent });
        // Pion choisi dans le panneau : anneau blanc épais, visible sans dépendre de la couleur
        if (token.id === selectedTokenId) {
          g.circle(x, y, radius + 5).stroke({ width: 3, color: color.text.primary });
        }
      }
    },
    [grid, tokens, selectedTokenId],
  );

  return (
    // Le canvas n'est pas lisible par un lecteur d'écran : la vue textuelle voisine porte
    // la même information. role="img" résume la zone au lieu de la laisser muette.
    <div
      ref={containerRef}
      className="dk-map-canvas"
      role="img"
      aria-label="Carte de la scène. La liste des pions et de leurs cases est donnée à côté."
    >
      <Application resizeTo={containerRef} background={color.bg.raised} antialias>
        <pixiContainer label="grille">
          <pixiGraphics draw={drawGrid} />
        </pixiContainer>
        <pixiContainer label="pions">
          <pixiGraphics draw={drawTokens} />
        </pixiContainer>
      </Application>
    </div>
  );
}
