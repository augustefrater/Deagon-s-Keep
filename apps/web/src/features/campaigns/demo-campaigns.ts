import type { CampaignSummary } from './campaign-types';

/**
 * Données de démonstration, en attendant la route `GET /api/campaigns` du serveur.
 * À supprimer dès que l'API existe (le composant ne dépend que de `CampaignSummary`).
 */
export const demoCampaigns: CampaignSummary[] = [
  {
    id: 'demo',
    name: 'La Crypte du Roi-Liche',
    system: 'dnd2024',
    role: 'gm',
    playerCount: 4,
    lastPlayedAt: '2026-12-05',
    createdAt: '2026-09-12',
  },
  {
    id: 'brumes',
    name: 'Les Brumes de Valcendre',
    system: 'dnd2014',
    role: 'player',
    playerCount: 5,
    lastPlayedAt: '2026-12-01',
    createdAt: '2026-06-03',
  },
  {
    id: 'citadelle',
    name: 'La Citadelle engloutie',
    system: 'pathfinder2',
    role: 'gm',
    playerCount: 3,
    lastPlayedAt: '2026-11-20',
    createdAt: '2026-10-01',
  },
  {
    id: 'marche',
    name: 'Le Marché des Ombres',
    system: 'dnd2024',
    role: 'player',
    playerCount: 6,
    lastPlayedAt: '2026-11-28',
    createdAt: '2026-08-15',
  },
  {
    id: 'dragon-ecaille',
    name: "L'Écaille d'Azur",
    system: 'dnd2024',
    role: 'gm',
    playerCount: 4,
    lastPlayedAt: null,
    createdAt: '2026-12-02',
  },
  {
    id: 'route-sel',
    name: 'La Route du Sel',
    system: 'dnd2014',
    role: 'gm',
    playerCount: 2,
    lastPlayedAt: '2026-10-10',
    createdAt: '2026-04-21',
  },
  {
    id: 'tour-mage',
    name: 'La Tour du Mage fou',
    system: 'pathfinder2',
    role: 'player',
    playerCount: 4,
    lastPlayedAt: '2026-09-30',
    createdAt: '2026-03-08',
  },
  {
    id: 'foret',
    name: 'Sous la Forêt de Lune',
    system: 'dnd2024',
    role: 'player',
    playerCount: 5,
    lastPlayedAt: '2026-12-07',
    createdAt: '2026-11-11',
  },
];
