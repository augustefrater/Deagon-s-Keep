export type GameSystem = 'dnd2014' | 'dnd2024' | 'pathfinder2';
export type CampaignRole = 'gm' | 'player';

/** Résumé d'une campagne pour la liste. Sera remplacé par le type du contrat OpenAPI. */
export interface CampaignSummary {
  id: string;
  name: string;
  system: GameSystem;
  /** Rôle de l'utilisateur connecté dans cette campagne. */
  role: CampaignRole;
  playerCount: number;
  /** Dates ISO 8601. */
  lastPlayedAt: string | null;
  createdAt: string;
  /** Illustration carrée. Sans elle, la vignette affiche l'initiale de la campagne. */
  coverUrl?: string;
}

export const systemLabels: Record<GameSystem, string> = {
  dnd2014: 'D&D 5e (2014)',
  dnd2024: 'D&D 5e (2024)',
  pathfinder2: 'Pathfinder 2e',
};

export const roleLabels: Record<CampaignRole, string> = {
  gm: 'Maître du jeu',
  player: 'Joueur',
};
