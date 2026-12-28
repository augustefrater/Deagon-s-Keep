import type { IconName } from '@/shared/ui/icon-paths';

/** Types du tableau de bord MJ. Seront remplacés par ceux du contrat OpenAPI. */

export interface CampaignMap {
  id: string;
  name: string;
  columns: number;
  rows: number;
  /** Image vue de dessus, au même rapport largeur/hauteur que la grille. */
  imageUrl?: string;
}

export interface Creature {
  id: string;
  name: string;
  /** « Magicienne 5 », « Gobelin (mêlée) »... */
  description: string;
  /** Joueur qui incarne le personnage ; absent pour un PNJ. */
  playerName?: string;
  armorClass: number;
  passivePerception: number;
  spellSaveDc?: number;
  hitPoints: { current: number; max: number; temporary: number };
  conditions: string[];
  /** Icône du médaillon (classe ou type de créature). Sans elle : l'initiale du nom. */
  icon?: IconName;
}

export interface Playlist {
  id: string;
  name: string;
  icon?: IconName;
  tracks: string[];
}

export interface DashboardData {
  campaignName: string;
  currentMapId: string;
  maps: CampaignMap[];
  players: Creature[];
  npcs: Creature[];
  playlists: Playlist[];
}
