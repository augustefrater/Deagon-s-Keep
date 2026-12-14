import { cellLabel } from '@/features/map/grid';
import type { MapToken } from '@/features/map/map-types';

/** « Assassin, case C1 (caché aux joueurs) » : texte du pion, repris tel quel par la vue textuelle. */
export function describeToken(token: MapToken) {
  const hidden = token.hiddenFromPlayers ? ' (caché aux joueurs)' : '';
  return `${token.name}, case ${cellLabel({ col: token.x, row: token.y })}${hidden}`;
}
