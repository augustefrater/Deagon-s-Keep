/** Sous-pages du tableau de bord MJ (segment d'URL). */
export type DashboardSection = 'cartes' | 'joueurs' | 'pnj' | 'musique';

/** Construction des URL : une seule source pour les liens et le routeur. */
export const paths = {
  home: () => '/',
  login: () => '/connexion',
  register: () => '/inscription',
  campaigns: () => '/campagnes',
  characters: () => '/personnages',
  profile: () => '/profil',
  settings: () => '/parametres',
  faq: () => '/faq',
  contact: () => '/contact',
  credits: () => '/credits',
  dashboard: (campaignId: string) => `/campagnes/${encodeURIComponent(campaignId)}`,
  dashboardSection: (campaignId: string, section: DashboardSection) =>
    `/campagnes/${encodeURIComponent(campaignId)}/${section}`,
  gameMaster: (campaignId: string) => `/campagnes/${encodeURIComponent(campaignId)}/mj`,
  playerView: (campaignId: string) => `/campagnes/${encodeURIComponent(campaignId)}/table`,
};
