import { useMemo, useState } from 'react';

import { CampaignCard } from '@/features/campaigns/CampaignCard';
import { CampaignFiltersPanel } from '@/features/campaigns/CampaignFiltersPanel';
import { demoCampaigns } from '@/features/campaigns/demo-campaigns';
import { defaultFilters, filterCampaigns } from '@/features/campaigns/filter-campaigns';
import { PageHeading } from '@/shared/a11y/PageHeading';
import { SearchField } from '@/shared/ui/SearchField';

function countLabel(count: number) {
  if (count === 0) return 'Aucune campagne ne correspond à ces critères.';
  return count === 1 ? '1 campagne' : `${count} campagnes`;
}

export function CampaignsPage() {
  const [filters, setFilters] = useState(defaultFilters);
  const campaigns = useMemo(() => filterCampaigns(demoCampaigns, filters), [filters]);

  return (
    <div className="dk-stack">
      <PageHeading>Mes campagnes</PageHeading>
      {/* Ordre du DOM = ordre de lecture : recherche, résultats, filtres, grille. Sur grand
          écran, la grille place les filtres à droite sans changer cet ordre (WCAG 1.3.2). */}
      <div className="dk-campaigns">
        <div className="dk-campaigns__search">
          <SearchField
            label="Rechercher une campagne"
            hideLabel
            placeholder="Rechercher une campagne"
            value={filters.query}
            onChange={(query) => setFilters({ ...filters, query })}
          />
        </div>
        {/* Annonce le nombre de résultats après chaque recherche ou filtre (WCAG 4.1.3) */}
        <p role="status" className="dk-campaigns__count">
          {countLabel(campaigns.length)}
        </p>
        <CampaignFiltersPanel filters={filters} onChange={setFilters} />
        <ul className="dk-campaigns__grid" aria-label="Campagnes">
          {campaigns.map((campaign) => (
            <li key={campaign.id}>
              <CampaignCard campaign={campaign} />
            </li>
          ))}
        </ul>
      </div>
    </div>
  );
}
