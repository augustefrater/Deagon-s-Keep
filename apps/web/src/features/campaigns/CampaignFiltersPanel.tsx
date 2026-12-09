import { useState } from 'react';
import { Button as AriaButton, Disclosure, DisclosurePanel, Heading } from 'react-aria-components';

import { Button } from '@/shared/ui/Button';
import { CheckboxGroup } from '@/shared/ui/CheckboxGroup';
import { Select } from '@/shared/ui/Select';

import { roleLabels, systemLabels } from './campaign-types';
import { defaultFilters, sortLabels, type CampaignFilters } from './filter-campaigns';

export interface CampaignFiltersPanelProps {
  filters: CampaignFilters;
  onChange: (filters: CampaignFilters) => void;
}

/** Ouvert d'office sur grand écran ; replié sur mobile pour laisser voir les campagnes. */
function isWideScreen() {
  return window.matchMedia('(min-width: 48rem)').matches;
}

/**
 * Panneau « Filtres » de la maquette. Chaque changement s'applique tout de suite.
 * Le titre est un bouton qui replie le panneau (motif ARIA « disclosure »).
 */
export function CampaignFiltersPanel({ filters, onChange }: CampaignFiltersPanelProps) {
  const isDefault =
    !filters.systems.length && !filters.roles.length && filters.sort === defaultFilters.sort;

  const [expanded, setExpanded] = useState(isWideScreen);

  return (
    <Disclosure className="dk-filters" isExpanded={expanded} onExpandedChange={setExpanded}>
      <Heading level={2} className="dk-filters__heading">
        <AriaButton slot="trigger" className="dk-filters__toggle">
          Filtres
          <span aria-hidden="true" className="dk-filters__chevron">
            ▾
          </span>
        </AriaButton>
      </Heading>
      <DisclosurePanel className="dk-filters__panel">
        <Select
          label="Trier par"
          options={sortLabels}
          value={filters.sort}
          onChange={(sort) => onChange({ ...filters, sort })}
        />
        <CheckboxGroup
          label="Système de jeu"
          options={systemLabels}
          value={filters.systems}
          onChange={(systems) => onChange({ ...filters, systems })}
        />
        <CheckboxGroup
          label="Mon rôle"
          options={roleLabels}
          value={filters.roles}
          onChange={(roles) => onChange({ ...filters, roles })}
        />
        <Button
          variant="secondary"
          isDisabled={isDefault}
          onPress={() => onChange({ ...defaultFilters, query: filters.query })}
        >
          Réinitialiser les filtres
        </Button>
      </DisclosurePanel>
    </Disclosure>
  );
}
