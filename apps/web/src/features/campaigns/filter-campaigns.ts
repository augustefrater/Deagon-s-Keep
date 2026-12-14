import type { CampaignRole, CampaignSummary, GameSystem } from './campaign-types';

export type CampaignSort = 'lastPlayed' | 'created' | 'name' | 'players';

export const sortLabels: Record<CampaignSort, string> = {
  lastPlayed: 'Dernière partie',
  created: 'Date de création',
  name: 'Nom (A à Z)',
  players: 'Nombre de joueurs',
};

export interface CampaignFilters {
  query: string;
  /** Vide : tous les systèmes. */
  systems: GameSystem[];
  /** Vide : tous les rôles. */
  roles: CampaignRole[];
  sort: CampaignSort;
}

export const defaultFilters: CampaignFilters = {
  query: '',
  systems: [],
  roles: [],
  sort: 'lastPlayed',
};

/** Recherche sans tenir compte de la casse ni des accents (« ecaille » trouve « Écaille »). */
function normalize(text: string) {
  return text
    .normalize('NFD')
    .replace(/\p{Diacritic}/gu, '')
    .toLocaleLowerCase('fr');
}

const compare: Record<CampaignSort, (a: CampaignSummary, b: CampaignSummary) => number> = {
  // Les campagnes jamais jouées passent en dernier
  lastPlayed: (a, b) => (b.lastPlayedAt ?? '').localeCompare(a.lastPlayedAt ?? ''),
  created: (a, b) => b.createdAt.localeCompare(a.createdAt),
  name: (a, b) => a.name.localeCompare(b.name, 'fr'),
  players: (a, b) => b.playerCount - a.playerCount,
};

export function filterCampaigns(campaigns: CampaignSummary[], filters: CampaignFilters) {
  const query = normalize(filters.query.trim());
  return campaigns
    .filter((campaign) => !query || normalize(campaign.name).includes(query))
    .filter((campaign) => !filters.systems.length || filters.systems.includes(campaign.system))
    .filter((campaign) => !filters.roles.length || filters.roles.includes(campaign.role))
    .toSorted(compare[filters.sort]);
}
