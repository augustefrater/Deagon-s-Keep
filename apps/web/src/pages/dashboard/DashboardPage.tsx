import { Link } from 'react-router';

import { paths, type DashboardSection } from '@/app/paths';
import { useDashboard } from '@/features/dashboard/useDashboard';
import { PageHeading } from '@/shared/a11y/PageHeading';
import { LinkButton } from '@/shared/ui/Button';
import { Icon } from '@/shared/ui/Icon';
import type { IconName } from '@/shared/ui/icon-paths';

interface Tile {
  section: DashboardSection;
  title: string;
  summary: string;
  icon: IconName;
}

/**
 * Tableau de bord MJ (maquette : six vignettes). Chaque vignette est un lien vers sa
 * sous-page, avec un résumé lisible ; l'icône est décorative.
 */
export function DashboardPage() {
  const { campaignId, data } = useDashboard();
  const currentMap = data.maps.find((map) => map.id === data.currentMapId);
  const plural = (count: number, one: string, many: string) => `${count} ${count > 1 ? many : one}`;

  const tiles: Tile[] = [
    {
      section: 'cartes',
      title: 'Cartes',
      summary: plural(data.maps.length, 'carte', 'cartes'),
      icon: 'map',
    },
    {
      section: 'joueurs',
      title: 'Joueurs',
      summary: plural(data.players.length, 'personnage', 'personnages'),
      icon: 'helm',
    },
    {
      section: 'pnj',
      title: 'Personnages non joueurs',
      summary: plural(data.npcs.length, 'PNJ', 'PNJ'),
      icon: 'goblin',
    },
    {
      section: 'musique',
      title: 'Musique',
      summary: plural(data.playlists.length, 'liste de lecture', 'listes de lecture'),
      icon: 'lyre',
    },
  ];

  return (
    <div className="dk-stack">
      <div className="dk-table-toolbar">
        <LinkButton variant="subtle" href={paths.campaigns()}>
          <span aria-hidden="true">◀</span>&nbsp;Mes campagnes
        </LinkButton>
        <div>
          <PageHeading>{data.campaignName}</PageHeading>
          <p className="dk-subtitle">Tableau de bord du maître du jeu</p>
        </div>
      </div>

      <section className="dk-current-map" aria-labelledby="carte-actuelle">
        <div className="dk-current-map__preview" aria-hidden="true">
          {currentMap?.imageUrl && <img src={currentMap.imageUrl} alt="" />}
        </div>
        <div className="dk-stack">
          <h2 id="carte-actuelle">Carte actuelle</h2>
          <p className="dk-current-map__name">{currentMap?.name ?? 'Aucune carte choisie'}</p>
          <div className="dk-row">
            <LinkButton href={paths.gameMaster(campaignId)}>Ouvrir la table</LinkButton>
            <LinkButton variant="secondary" href={paths.dashboardSection(campaignId, 'cartes')}>
              Changer de carte
            </LinkButton>
          </div>
        </div>
      </section>

      <ul className="dk-tiles" aria-label="Préparation de la partie">
        {tiles.map((tile) => (
          <li key={tile.section}>
            <Link to={paths.dashboardSection(campaignId, tile.section)} className="dk-tile">
              <span className="dk-tile__icon" aria-hidden="true">
                <Icon name={tile.icon} />
              </span>
              <span className="dk-tile__title">{tile.title}</span>
              {/* Séparateur pour le nom accessible du lien (« Joueurs, 4 personnages ») */}
              <span className="dk-visually-hidden">,</span>{' '}
              <span className="dk-tile__summary">{tile.summary}</span>
            </Link>
          </li>
        ))}
      </ul>
    </div>
  );
}
