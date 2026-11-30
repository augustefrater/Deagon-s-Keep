import { createContext, use, useCallback, useState, type ReactNode } from 'react';

export type Politeness = 'polite' | 'assertive';
type Announce = (message: string, politeness?: Politeness) => void;

const AnnouncerContext = createContext<Announce | null>(null);

interface Message {
  id: number;
  text: string;
}

/**
 * Régions aria-live de l'application (journal de combat, jets de dés, état de connexion...).
 *
 * Les régions existent dès le chargement de la page : un lecteur d'écran n'annonce pas une
 * région ajoutée en même temps que son contenu. Chaque message remplace le précédent par un
 * nouveau nœud, ce qui permet d'annoncer deux fois de suite le même texte.
 */
export function AnnouncerProvider({ children }: { children: ReactNode }) {
  const [polite, setPolite] = useState<Message>({ id: 0, text: '' });
  const [assertive, setAssertive] = useState<Message>({ id: 0, text: '' });

  const announce = useCallback<Announce>((text, politeness = 'polite') => {
    const set = politeness === 'assertive' ? setAssertive : setPolite;
    set((previous) => ({ id: previous.id + 1, text }));
  }, []);

  return (
    <AnnouncerContext value={announce}>
      {children}
      <div className="dk-visually-hidden" aria-live="polite" aria-atomic="true">
        <span key={polite.id}>{polite.text}</span>
      </div>
      <div className="dk-visually-hidden" aria-live="assertive" aria-atomic="true">
        <span key={assertive.id}>{assertive.text}</span>
      </div>
    </AnnouncerContext>
  );
}

// eslint-disable-next-line react-refresh/only-export-components -- hook lié au fournisseur
export function useAnnounce(): Announce {
  const announce = use(AnnouncerContext);
  if (!announce) {
    throw new Error('useAnnounce doit être utilisé sous <AnnouncerProvider>.');
  }
  return announce;
}
