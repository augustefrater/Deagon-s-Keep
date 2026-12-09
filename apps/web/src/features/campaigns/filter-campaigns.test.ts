import { describe, expect, it } from 'vitest';

import { demoCampaigns } from './demo-campaigns';
import { defaultFilters, filterCampaigns } from './filter-campaigns';

const names = (filters: Partial<typeof defaultFilters>) =>
  filterCampaigns(demoCampaigns, { ...defaultFilters, ...filters }).map((c) => c.name);

describe('filterCampaigns', () => {
  it('cherche sans tenir compte des accents ni de la casse', () => {
    expect(names({ query: 'ECAILLE' })).toEqual(["L'Écaille d'Azur"]);
  });

  it('combine système et rôle', () => {
    expect(names({ systems: ['pathfinder2'], roles: ['gm'] })).toEqual(['La Citadelle engloutie']);
  });

  it('trie par dernière partie, les campagnes jamais jouées en dernier', () => {
    const sorted = names({});
    expect(sorted[0]).toBe('Sous la Forêt de Lune');
    expect(sorted.at(-1)).toBe("L'Écaille d'Azur");
  });

  it('trie par nom selon l’ordre alphabétique français', () => {
    expect(names({ sort: 'name' }).slice(0, 2)).toEqual([
      "L'Écaille d'Azur",
      'La Citadelle engloutie',
    ]);
  });

  it('ne modifie pas la liste d’origine', () => {
    const before = demoCampaigns.map((c) => c.id);
    filterCampaigns(demoCampaigns, { ...defaultFilters, sort: 'name' });
    expect(demoCampaigns.map((c) => c.id)).toEqual(before);
  });
});
