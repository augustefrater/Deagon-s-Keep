import { render, screen } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { describe, expect, it } from 'vitest';

import { expectNoAxeViolations } from '@/test/axe';

import { Tab, TabList, TabPanel, Tabs } from './Tabs';

function Example() {
  return (
    <Tabs>
      <TabList aria-label="Panneau de la table">
        <Tab id="journal">Journal</Tab>
        <Tab id="pions">Pions</Tab>
        <Tab id="actions">Actions</Tab>
      </TabList>
      <TabPanel id="journal">Aucun évènement.</TabPanel>
      <TabPanel id="pions">Aucun pion.</TabPanel>
      <TabPanel id="actions">Sélectionnez un pion.</TabPanel>
    </Tabs>
  );
}

describe('onglets', () => {
  it('suivent le motif ARIA : flèches pour changer d’onglet, panneau relié', async () => {
    const user = userEvent.setup();
    const { container } = render(<Example />);

    const [journal, pions] = screen.getAllByRole('tab');
    expect(journal).toHaveAttribute('aria-selected', 'true');
    expect(screen.getByRole('tabpanel')).toHaveTextContent('Aucun évènement.');

    await user.tab();
    expect(journal).toHaveFocus();
    await user.keyboard('{ArrowRight}');

    expect(pions).toHaveFocus();
    expect(pions).toHaveAttribute('aria-selected', 'true');
    expect(screen.getByRole('tabpanel', { name: 'Pions' })).toHaveTextContent('Aucun pion.');
    await expectNoAxeViolations(container);
  });
});
