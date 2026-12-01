import { isRouteErrorResponse, useRouteError } from 'react-router';

/** Affichée quand une route lève une erreur. Autonome : elle ne dépend d'aucune mise en page. */
export function ErrorPage() {
  const error = useRouteError();
  const detail = isRouteErrorResponse(error)
    ? `${error.status} ${error.statusText}`
    : error instanceof Error
      ? error.message
      : null;

  return (
    <main id="contenu" className="dk-app-main">
      <h1>Une erreur est survenue</h1>
      <p>La page n&apos;a pas pu s&apos;afficher. Rechargez la page ou revenez à l&apos;accueil.</p>
      {detail && <p>Détail : {detail}</p>}
      <p>
        <a href="/">Retour à l&apos;accueil</a>
      </p>
    </main>
  );
}
