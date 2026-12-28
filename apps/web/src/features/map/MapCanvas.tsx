import { color } from '@dragons-keep/design-tokens';
import { Application, extend, useApplication } from '@pixi/react';
import { Assets, Container, Graphics, Sprite, type Texture } from 'pixi.js';
import { useCallback, useEffect, useRef, useState, type ReactNode } from 'react';

import { cellToPixel, type GridSpec } from './grid';
import type { MapToken } from './map-types';

// @pixi/react 8 n'enregistre que les classes PixiJS utilisées (bundle plus léger)
extend({ Container, Graphics, Sprite });

export interface MapCanvasProps {
  grid: GridSpec;
  columns: number;
  rows: number;
  /** Image de fond, étirée sur toute la grille. Ignorée pour une grille hexagonale. */
  backgroundUrl?: string;
  tokens: MapToken[];
  selectedTokenId?: string | null;
}

function hexCorners(cx: number, cy: number, size: number): number[] {
  return Array.from({ length: 6 }, (_, i) => {
    const angle = (Math.PI / 180) * (60 * i - 30);
    return [cx + size * Math.cos(angle), cy + size * Math.sin(angle)];
  }).flat();
}

/** Charge l'image de fond ; la carte reste utilisable (grille seule) si elle est introuvable. */
function useBackground(url: string | undefined): Texture | null {
  const [loaded, setLoaded] = useState<{ url: string; texture: Texture } | null>(null);
  useEffect(() => {
    if (!url) return;
    let cancelled = false;
    Assets.load<Texture>(url)
      .then((texture) => {
        if (!cancelled) setLoaded({ url, texture });
      })
      .catch(() => undefined);
    return () => {
      cancelled = true;
    };
  }, [url]);
  return loaded && loaded.url === url ? loaded.texture : null;
}

/** Met la scène à l'échelle pour que la carte entière tienne dans le canvas, centrée. */
function FitToScreen({
  width,
  height,
  children,
}: {
  width: number;
  height: number;
  children: ReactNode;
}) {
  const { app, isInitialised } = useApplication();
  const [screen, setScreen] = useState({ width, height });

  useEffect(() => {
    if (!isInitialised) return;
    const { renderer } = app;
    const update = () =>
      setScreen({ width: renderer.screen.width, height: renderer.screen.height });
    update();
    renderer.on('resize', update);
    return () => {
      renderer.off('resize', update);
    };
  }, [app, isInitialised]);

  const scale = Math.min(screen.width / width, screen.height / height);
  return (
    <pixiContainer
      scale={scale}
      x={(screen.width - width * scale) / 2}
      y={(screen.height - height * scale) / 2}
    >
      {children}
    </pixiContainer>
  );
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
  backgroundUrl,
  tokens,
  selectedTokenId = null,
}: MapCanvasProps) {
  const containerRef = useRef<HTMLDivElement>(null);
  const background = useBackground(grid.kind === 'square' ? backgroundUrl : undefined);
  // Du centre de la dernière case à son bord : une demi-case carrée, ou le rayon de l'hexagone
  const margin = grid.kind === 'square' ? grid.cellSize / 2 : grid.cellSize;
  const lastCell = cellToPixel(grid, { col: columns - 1, row: rows - 1 });
  const width = lastCell.x + margin;
  const height = lastCell.y + margin;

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
      g.stroke({ width: 1, color: color.bg.canvas, alpha: 0.35 });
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
      <Application resizeTo={containerRef} background={color.bg.canvas} antialias>
        <FitToScreen width={width} height={height}>
          {background && (
            <pixiSprite texture={background} width={width} height={height} label="fond" />
          )}
          <pixiContainer label="grille">
            <pixiGraphics draw={drawGrid} />
          </pixiContainer>
          <pixiContainer label="pions">
            <pixiGraphics draw={drawTokens} />
          </pixiContainer>
        </FitToScreen>
      </Application>
    </div>
  );
}
