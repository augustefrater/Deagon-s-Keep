import type { LogEntry } from '@/features/session/session-store';

const timeFormat = new Intl.DateTimeFormat('fr-FR', { timeStyle: 'short' });

/**
 * Journal de la partie (maquette : onglet « Logs »). `role="log"` en fait une région
 * annoncée poliment : chaque nouvel évènement est lu sans interrompre l'utilisateur.
 */
export function SessionLog({ entries }: { entries: LogEntry[] }) {
  return (
    <div className="dk-log">
      {entries.length === 0 && <p>Aucun évènement pour le moment.</p>}
      <div role="log" aria-label="Journal de la partie">
        <ol className="dk-log__list">
          {entries.map((entry) => (
            <li key={entry.id} className="dk-log__entry">
              <time dateTime={new Date(entry.at).toISOString()} className="dk-log__time">
                {timeFormat.format(entry.at)}
              </time>
              {entry.text}
            </li>
          ))}
        </ol>
      </div>
    </div>
  );
}
