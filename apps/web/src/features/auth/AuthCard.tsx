import type { ReactNode } from 'react';

import { PageHeading } from '@/shared/a11y/PageHeading';

/** Carte centrée des écrans de connexion et d'inscription (maquette Figma). */
export function AuthCard({
  title,
  children,
  footer,
}: {
  title: string;
  children: ReactNode;
  footer: ReactNode;
}) {
  return (
    <div className="dk-auth">
      <div className="dk-auth__card">
        <PageHeading>{title}</PageHeading>
        {children}
      </div>
      <p className="dk-auth__footer">{footer}</p>
    </div>
  );
}

/**
 * Erreur générale du formulaire. `role="alert"` la fait annoncer dès son apparition ; le
 * conteneur reste dans la page pour que l'annonce soit fiable.
 */
export function FormAlert({ message }: { message: string | null }) {
  return (
    <div role="alert" className={message ? 'dk-form-alert' : undefined}>
      {message}
    </div>
  );
}
