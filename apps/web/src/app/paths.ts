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
  gameMaster: (campaignId: string) => `/campagnes/${encodeURIComponent(campaignId)}/mj`,
  playerView: (campaignId: string) => `/campagnes/${encodeURIComponent(campaignId)}/table`,
};
