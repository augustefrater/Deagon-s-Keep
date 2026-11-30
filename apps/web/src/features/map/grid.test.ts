import { describe, expect, it } from 'vitest';

import { cellLabel, cellToPixel, distanceInCells, pixelToCell, type GridSpec } from './grid';

const square: GridSpec = { kind: 'square', cellSize: 50 };
const hex: GridSpec = { kind: 'hex', cellSize: 30 };

describe('grille carrée', () => {
  it('place le centre de la case au milieu', () => {
    expect(cellToPixel(square, { col: 0, row: 0 })).toEqual({ x: 25, y: 25 });
    expect(cellToPixel(square, { col: 2, row: 1 })).toEqual({ x: 125, y: 75 });
  });

  it('retrouve la case d’un point, bords compris', () => {
    expect(pixelToCell(square, { x: 0, y: 0 })).toEqual({ col: 0, row: 0 });
    expect(pixelToCell(square, { x: 49.9, y: 50 })).toEqual({ col: 0, row: 1 });
  });

  it('compte une diagonale comme une case', () => {
    expect(distanceInCells('square', { col: 0, row: 0 }, { col: 3, row: 2 })).toBe(3);
    expect(distanceInCells('square', { col: 4, row: 4 }, { col: 4, row: 4 })).toBe(0);
  });
});

describe('grille hexagonale', () => {
  it('retrouve chaque case depuis son centre (aller-retour)', () => {
    for (let col = -5; col <= 5; col++) {
      for (let row = -5; row <= 5; row++) {
        expect(pixelToCell(hex, cellToPixel(hex, { col, row }))).toEqual({ col, row });
      }
    }
  });

  it('reste dans la même case près du centre', () => {
    const center = cellToPixel(hex, { col: 2, row: 3 });
    expect(pixelToCell(hex, { x: center.x + 10, y: center.y - 10 })).toEqual({ col: 2, row: 3 });
  });

  it('mesure la distance en pas hexagonaux', () => {
    expect(distanceInCells('hex', { col: 0, row: 0 }, { col: 1, row: 0 })).toBe(1);
    expect(distanceInCells('hex', { col: 0, row: 0 }, { col: 1, row: -1 })).toBe(1);
    expect(distanceInCells('hex', { col: 0, row: 0 }, { col: 2, row: 2 })).toBe(4);
    expect(distanceInCells('hex', { col: -1, row: 2 }, { col: 1, row: -1 })).toBe(3);
  });
});

describe('cellLabel', () => {
  it.each([
    [{ col: 0, row: 0 }, 'A1'],
    [{ col: 2, row: 9 }, 'C10'],
    [{ col: 25, row: 0 }, 'Z1'],
    [{ col: 26, row: 0 }, 'AA1'],
    [{ col: 27, row: 4 }, 'AB5'],
  ])('nomme %o « %s »', (cell, label) => {
    expect(cellLabel(cell)).toBe(label);
  });

  it('garde des coordonnées brutes hors du plateau', () => {
    expect(cellLabel({ col: -1, row: 2 })).toBe('(-1, 2)');
  });
});
