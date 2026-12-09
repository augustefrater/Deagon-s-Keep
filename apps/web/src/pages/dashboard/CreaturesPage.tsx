import { CreatureCard } from '@/features/dashboard/CreatureCard';
import { DashboardSubpage } from '@/features/dashboard/DashboardSubpage';
import { useDashboard } from '@/features/dashboard/useDashboard';

/** Joueurs ou PNJ de la campagne (maquette : bandeaux bleus avec CA, PP, DD et PV). */
export function CreaturesPage({ kind }: { kind: 'players' | 'npcs' }) {
  const { data } = useDashboard();
  const creatures = kind === 'players' ? data.players : data.npcs;
  const title = kind === 'players' ? 'Joueurs' : 'Personnages non joueurs';

  return (
    <DashboardSubpage title={title}>
      {creatures.length === 0 ? (
        <p>Personne pour l’instant.</p>
      ) : (
        <ul className="dk-creatures" aria-label={title}>
          {creatures.map((creature) => (
            <li key={creature.id}>
              <CreatureCard creature={creature} />
            </li>
          ))}
        </ul>
      )}
    </DashboardSubpage>
  );
}

export function PlayersPage() {
  return <CreaturesPage kind="players" />;
}

export function NpcsPage() {
  return <CreaturesPage kind="npcs" />;
}
