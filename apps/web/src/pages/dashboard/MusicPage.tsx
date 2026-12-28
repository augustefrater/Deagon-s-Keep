import { DashboardSubpage } from '@/features/dashboard/DashboardSubpage';
import { useDashboard } from '@/features/dashboard/useDashboard';
import { Icon } from '@/shared/ui/Icon';

/**
 * Listes de lecture de la campagne (maquette : vignettes et titres). La lecture audio
 * arrivera avec le stockage des fichiers côté serveur ; rien ne démarre seul (WCAG 1.4.2).
 */
export function MusicPage() {
  const { data } = useDashboard();

  return (
    <DashboardSubpage title="Musique">
      <ul className="dk-playlists" aria-label="Listes de lecture">
        {data.playlists.map((playlist) => (
          <li key={playlist.id} className="dk-playlist">
            <h2 className="dk-playlist__name">
              {playlist.icon && <Icon name={playlist.icon} />}
              {playlist.name}
            </h2>
            <ol className="dk-playlist__tracks">
              {playlist.tracks.map((track) => (
                <li key={track}>{track}</li>
              ))}
            </ol>
          </li>
        ))}
      </ul>
    </DashboardSubpage>
  );
}
