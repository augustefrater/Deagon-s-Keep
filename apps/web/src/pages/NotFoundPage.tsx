import { Link } from 'react-router';

import { PageHeading } from '@/shared/a11y/PageHeading';

export function NotFoundPage() {
  return (
    <div className="dk-stack">
      <PageHeading>Page introuvable</PageHeading>
      <p>Cette adresse ne correspond à aucune page.</p>
      <p>
        <Link to="/">Retour à l&apos;accueil</Link>
      </p>
    </div>
  );
}
