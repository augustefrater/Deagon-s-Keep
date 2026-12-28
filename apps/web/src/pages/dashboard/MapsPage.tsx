import { useState } from 'react';

import { DashboardSubpage } from '@/features/dashboard/DashboardSubpage';
import { useDashboard } from '@/features/dashboard/useDashboard';
import { useAnnounce } from '@/shared/a11y/Announcer';
import { Button } from '@/shared/ui/Button';

/** Choix de la carte affichée à la table (maquette : liste avec boutons « Select »). */
export function MapsPage() {
  const { data } = useDashboard();
  const announce = useAnnounce();
  // Local en attendant l'API : le choix n'est pas encore envoyé au serveur
  const [currentId, setCurrentId] = useState(data.currentMapId);

  return (
    <DashboardSubpage title="Cartes">
      <ul className="dk-list" aria-label="Cartes de la campagne">
        {data.maps.map((map) => {
          const isCurrent = map.id === currentId;
          return (
            <li key={map.id} className="dk-list__row">
              <span className="dk-list__thumb" aria-hidden="true">
                {map.imageUrl && <img src={map.imageUrl} alt="" loading="lazy" />}
              </span>
              <span className="dk-list__main">
                <span className="dk-list__title">{map.name}</span>
                <span className="dk-list__meta">
                  Grille de {map.columns} × {map.rows} cases
                </span>
              </span>
              {isCurrent ? (
                <span className="dk-badge">Carte actuelle</span>
              ) : (
                <Button
                  variant="secondary"
                  aria-label={`Afficher ${map.name}`}
                  onPress={() => {
                    setCurrentId(map.id);
                    announce(`${map.name} est maintenant la carte actuelle.`);
                  }}
                >
                  Afficher
                </Button>
              )}
            </li>
          );
        })}
      </ul>
    </DashboardSubpage>
  );
}
