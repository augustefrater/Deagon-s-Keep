import { Link } from 'react-router';

import { PageHeading } from '@/shared/a11y/PageHeading';
import { Icon } from '@/shared/ui/Icon';

export function NotFoundPage() {
  return (
    <div className="dk-stack dk-not-found">
      <span className="dk-not-found__icon">
        <Icon name="dragon" />
      </span>
      <PageHeading>Page introuvable</PageHeading>
      <p>Cette adresse ne correspond à aucune page.</p>
      <p>
        <Link to="/">Retour à l&apos;accueil</Link>
      </p>
    </div>
  );
}
