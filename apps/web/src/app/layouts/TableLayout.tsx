import { Outlet } from 'react-router';

/**
 * Mise en page de la vue joueurs, affichée sur un second écran ou une télévision :
 * pas d'en-tête ni de navigation, la carte occupe tout l'écran.
 */
export function TableLayout() {
  return (
    <main id="contenu" tabIndex={-1} className="dk-table-main">
      <Outlet />
    </main>
  );
}
