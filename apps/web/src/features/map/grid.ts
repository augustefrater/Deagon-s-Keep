/**
 * Géométrie de la grille, sans rendu (ADR-004 : « conversion des coordonnées dans un module
 * pur, testé sans rendu »). Utilisée par le canvas PixiJS et par la vue textuelle.
 *
 * - Grille carrée : une case = (col, row).
 * - Grille hexagonale : hexagones « pointe en haut », coordonnées axiales (col = q, row = r).
 *   Référence : https://www.redblobgames.com/grids/hexagons/
 *
 * Ces calculs servent à l'affichage (case survolée, distance affichée). Le serveur recalcule
 * tout au moment de l'action : aucune règle du jeu ne doit être décidée ici (ADR-001).
 */

export type GridKind = 'square' | 'hex';

export interface GridSpec {
  kind: GridKind;
  /** Carré : côté d'une case. Hexagone : distance du centre à un sommet. En pixels. */
  cellSize: number;
}

export interface Cell {
  col: number;
  row: number;
}

export interface Point {
  x: number;
  y: number;
}

const SQRT3 = Math.sqrt(3);

/** Centre de la case, en pixels. */
export function cellToPixel({ kind, cellSize }: GridSpec, { col, row }: Cell): Point {
  if (kind === 'square') {
    return { x: (col + 0.5) * cellSize, y: (row + 0.5) * cellSize };
  }
  return {
    x: cellSize * SQRT3 * (col + row / 2),
    y: cellSize * 1.5 * row,
  };
}

function roundAxial(q: number, r: number): Cell {
  const s = -q - r;
  let rq = Math.round(q);
  let rr = Math.round(r);
  const rs = Math.round(s);
  const dq = Math.abs(rq - q);
  const dr = Math.abs(rr - r);
  const ds = Math.abs(rs - s);
  if (dq > dr && dq > ds) rq = -rr - rs;
  else if (dr > ds) rr = -rq - rs;
  return { col: rq + 0, row: rr + 0 }; // + 0 : évite -0
}

/** Case qui contient le point (en pixels). */
export function pixelToCell({ kind, cellSize }: GridSpec, { x, y }: Point): Cell {
  if (kind === 'square') {
    return { col: Math.floor(x / cellSize), row: Math.floor(y / cellSize) };
  }
  const q = ((SQRT3 / 3) * x - (1 / 3) * y) / cellSize;
  const r = ((2 / 3) * y) / cellSize;
  return roundAxial(q, r);
}

/**
 * Distance en cases, pour l'affichage pendant un déplacement.
 * Carré : chaque diagonale compte pour une case (règle par défaut du SRD 5e).
 */
export function distanceInCells(kind: GridKind, a: Cell, b: Cell): number {
  const dc = a.col - b.col;
  const dr = a.row - b.row;
  if (kind === 'square') {
    return Math.max(Math.abs(dc), Math.abs(dr));
  }
  return (Math.abs(dc) + Math.abs(dr) + Math.abs(dc + dr)) / 2;
}

function columnLetters(index: number): string {
  let n = index;
  let letters = '';
  do {
    letters = String.fromCharCode(65 + (n % 26)) + letters;
    n = Math.floor(n / 26) - 1;
  } while (n >= 0);
  return letters;
}

/**
 * Nom lisible d'une case, comme sur un plateau : colonne en lettres, ligne en chiffres
 * à partir de 1 (col 0, row 0 → « A1 » ; col 27, row 4 → « AB5 »).
 * Utilisé par la vue textuelle et les annonces aux lecteurs d'écran.
 */
export function cellLabel({ col, row }: Cell): string {
  if (col < 0 || row < 0) return `(${col}, ${row})`;
  return `${columnLetters(col)}${row + 1}`;
}
