import { demoCampaigns } from '@/features/campaigns/demo-campaigns';

import type { DashboardData } from './dashboard-types';

/**
 * Données de démonstration du tableau de bord MJ, en attendant les routes du serveur.
 * Toutes les campagnes partagent ce contenu ; seul le nom change.
 */
export function getDemoDashboard(campaignId: string): DashboardData {
  const campaign = demoCampaigns.find((c) => c.id === campaignId);
  return {
    campaignName: campaign?.name ?? 'Campagne sans nom',
    currentMapId: 'cascade',
    maps: [
      { id: 'cascade', name: 'La Cascade aux Deux Ponts', columns: 20, rows: 15 },
      { id: 'taverne', name: 'Taverne du Griffon Ivre', columns: 12, rows: 10 },
      { id: 'crypte', name: 'Crypte, niveau 1', columns: 24, rows: 18 },
      { id: 'foret', name: 'Lisière de la forêt', columns: 30, rows: 20 },
    ],
    players: [
      {
        id: 'p1',
        name: 'Ysolde',
        description: 'Magicienne 5, École d’évocation',
        playerName: 'Camille',
        armorClass: 13,
        passivePerception: 12,
        spellSaveDc: 15,
        hitPoints: { current: 22, max: 27, temporary: 0 },
        conditions: [],
      },
      {
        id: 'p2',
        name: 'Brannoc',
        description: 'Guerrier 5, Champion',
        playerName: 'Léo',
        armorClass: 18,
        passivePerception: 14,
        hitPoints: { current: 44, max: 44, temporary: 5 },
        conditions: [],
      },
      {
        id: 'p3',
        name: 'Sylas',
        description: 'Roublard 5, Voleur',
        playerName: 'Inès',
        armorClass: 15,
        passivePerception: 16,
        hitPoints: { current: 9, max: 33, temporary: 0 },
        conditions: ['Empoisonné'],
      },
      {
        id: 'p4',
        name: 'Maëlle',
        description: 'Clerc 5, Domaine de la Vie',
        playerName: 'Noah',
        armorClass: 17,
        passivePerception: 15,
        spellSaveDc: 14,
        hitPoints: { current: 0, max: 38, temporary: 0 },
        conditions: ['Inconscient'],
      },
    ],
    npcs: [
      {
        id: 'n1',
        name: 'Capitaine gobelin',
        description: 'Humanoïde, FP 1',
        armorClass: 17,
        passivePerception: 9,
        hitPoints: { current: 21, max: 21, temporary: 0 },
        conditions: [],
      },
      {
        id: 'n2',
        name: 'Gobelin archer',
        description: 'Humanoïde, FP 1/4',
        armorClass: 15,
        passivePerception: 9,
        hitPoints: { current: 3, max: 7, temporary: 0 },
        conditions: ['À terre'],
      },
      {
        id: 'n3',
        name: 'Dame Orlane',
        description: 'Aubergiste, alliée',
        armorClass: 10,
        passivePerception: 13,
        hitPoints: { current: 9, max: 9, temporary: 0 },
        conditions: [],
      },
    ],
    playlists: [
      {
        id: 'exploration',
        name: 'Exploration',
        tracks: ['Brume du matin', 'Sentier oublié', 'Ruisseau'],
      },
      {
        id: 'combat',
        name: 'Combat',
        tracks: ['Tambours de guerre', 'Embuscade', 'Le dragon s’éveille'],
      },
      { id: 'taverne', name: 'Taverne', tracks: ['Gigue du Griffon', 'Chope pleine'] },
    ],
  };
}
