import type { ReactNode } from 'react';
import { Button, Disclosure, DisclosurePanel, Heading } from 'react-aria-components';

/**
 * Question de la FAQ, en accordéon (motif « disclosure ») : le bouton porte `aria-expanded`
 * et contrôle le panneau. Il est placé dans un titre de niveau 3 pour que la liste des
 * questions se parcoure aussi par les titres au lecteur d'écran.
 */
export function FaqItem({ question, children }: { question: string; children: ReactNode }) {
  return (
    <Disclosure className="dk-faq__item">
      <Heading level={3} className="dk-faq__question">
        <Button slot="trigger" className="dk-faq__trigger">
          <svg viewBox="0 0 24 24" aria-hidden="true" focusable="false" className="dk-faq__chevron">
            <path d="M9 6l6 6-6 6" />
          </svg>
          {question}
        </Button>
      </Heading>
      <DisclosurePanel className="dk-faq__answer">{children}</DisclosurePanel>
    </Disclosure>
  );
}
