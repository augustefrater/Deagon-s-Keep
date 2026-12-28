import cascadeUrl from '@/assets/maps/cascade.webp';
import crypteUrl from '@/assets/maps/crypte.webp';
import foretUrl from '@/assets/maps/foret.webp';
import taverneUrl from '@/assets/maps/taverne.webp';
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
      {
        id: 'cascade',
        name: 'La Cascade aux Deux Ponts',
        columns: 20,
        rows: 15,
        imageUrl: cascadeUrl,
      },
      {
        id: 'taverne',
        name: 'Taverne du Griffon Ivre',
        columns: 12,
        rows: 10,
        imageUrl: taverneUrl,
      },
      { id: 'crypte', name: 'Crypte, niveau 1', columns: 24, rows: 18, imageUrl: crypteUrl },
      { id: 'foret', name: 'Lisière de la forêt', columns: 30, rows: 20, imageUrl: foretUrl },
    ],
    players: [
      {
        id: 'p1',
        icon: 'wizard',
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
        icon: 'warrior',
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
        icon: 'rogue',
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
        icon: 'cleric',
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
        icon: 'goblin',
        name: 'Capitaine gobelin',
        description: 'Humanoïde, FP 1',
        armorClass: 17,
        passivePerception: 9,
        hitPoints: { current: 21, max: 21, temporary: 0 },
        conditions: [],
      },
      {
        id: 'n2',
        icon: 'archer',
        name: 'Gobelin archer',
        description: 'Humanoïde, FP 1/4',
        armorClass: 15,
        passivePerception: 9,
        hitPoints: { current: 3, max: 7, temporary: 0 },
        conditions: ['À terre'],
      },
      {
        id: 'n3',
        icon: 'beer',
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
        icon: 'compass',
        name: 'Exploration',
        tracks: ['Brume du matin', 'Sentier oublié', 'Ruisseau'],
      },
      {
        id: 'combat',
        icon: 'swords',
        name: 'Combat',
        tracks: ['Tambours de guerre', 'Embuscade', 'Le dragon s’éveille'],
      },
      {
        id: 'taverne',
        name: 'Taverne',
        icon: 'beer',
        tracks: ['Gigue du Griffon', 'Chope pleine'],
      },
    ],
  };
}
