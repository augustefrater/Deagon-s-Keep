import type { ReactNode } from 'react';

import { paths } from '@/app/paths';
import { PageHeading } from '@/shared/a11y/PageHeading';
import { LinkButton } from '@/shared/ui/Button';

import { useDashboard } from './useDashboard';

/** Gabarit des sous-pages du tableau de bord : retour, titre, nom de la campagne. */
export function DashboardSubpage({
  title,
  actions,
  children,
}: {
  title: string;
  actions?: ReactNode;
  children: ReactNode;
}) {
  const { campaignId, data } = useDashboard();
  return (
    <div className="dk-stack">
      <div className="dk-table-toolbar">
        <LinkButton variant="subtle" href={paths.dashboard(campaignId)}>
          <span aria-hidden="true">◀</span>&nbsp;Tableau de bord
        </LinkButton>
        <div>
          <PageHeading>{title}</PageHeading>
          <p className="dk-subtitle">{data.campaignName}</p>
        </div>
        {actions}
      </div>
      {children}
    </div>
  );
}
