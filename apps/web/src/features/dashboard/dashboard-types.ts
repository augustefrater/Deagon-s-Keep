/** Types du tableau de bord MJ. Seront remplacés par ceux du contrat OpenAPI. */

export interface CampaignMap {
  id: string;
  name: string;
  columns: number;
  rows: number;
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
}

export interface Playlist {
  id: string;
  name: string;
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
