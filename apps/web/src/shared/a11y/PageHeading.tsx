import type { ReactNode } from 'react';

/**
 * Titre principal d'une page. Il reçoit le focus après chaque navigation (voir `useRouteFocus`),
 * pour que le lecteur d'écran annonce la nouvelle page. Une seule occurrence par page.
 */
export function PageHeading({
  children,
  hidden = false,
}: {
  children: ReactNode;
  hidden?: boolean;
}) {
  return (
    <h1 tabIndex={-1} className={hidden ? 'dk-visually-hidden' : undefined}>
      {children}
    </h1>
  );
}
