import { render, screen } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { useState } from 'react';
import { describe, expect, it } from 'vitest';

import type { MapToken } from '@/features/map/map-types';
import { expectNoAxeViolations } from '@/test/axe';

import { TablePanel } from './TablePanel';

const tokens: MapToken[] = [
  { id: 't1', name: 'Gobelin', x: 0, y: 0, hiddenFromPlayers: false },
  { id: 't2', name: 'Assassin', x: 2, y: 0, hiddenFromPlayers: true },
];
const log = [{ id: 2, at: Date.UTC(2026, 11, 9, 13, 5), text: 'Gobelin se déplace en A1.' }];

function Panel() {
  const [selected, setSelected] = useState<string | null>(null);
  return (
    <TablePanel tokens={tokens} log={log} selectedTokenId={selected} onSelectToken={setSelected} />
  );
}

describe('panneau de la table', () => {
  it('ouvre sur les pions, triés par nom, sans violation axe', async () => {
    const { container } = render(<Panel />);

    expect(screen.getByRole('tab', { name: 'Pions' })).toHaveAttribute('aria-selected', 'true');
    const options = screen.getAllByRole('option');
    expect(options.map((option) => option.textContent)).toEqual([
      'Assassin, case C1 (caché aux joueurs)',
      'Gobelin, case A1',
    ]);
    await expectNoAxeViolations(container);
  });

  it('détaille dans « Actions » le pion choisi au clavier', async () => {
    const user = userEvent.setup();
    render(<Panel />);

    expect(screen.queryByRole('heading', { name: 'Assassin' })).not.toBeInTheDocument();
    screen.getAllByRole('option')[0]!.focus();
    await user.keyboard('{Enter}');
    expect(screen.getAllByRole('option')[0]).toHaveAttribute('aria-selected', 'true');

    await user.click(screen.getByRole('tab', { name: 'Actions' }));
    expect(screen.getByRole('heading', { name: 'Assassin' })).toBeVisible();
    expect(screen.getByText('Case C1')).toBeVisible();
    expect(screen.getByText('Caché aux joueurs')).toBeVisible();
  });

  it('invite à choisir un pion quand aucun n’est sélectionné', async () => {
    const user = userEvent.setup();
    render(<Panel />);

    await user.click(screen.getByRole('tab', { name: 'Actions' }));
    expect(screen.getByText(/Choisissez un pion/)).toBeVisible();
  });

  it('affiche le journal dans une région annoncée', async () => {
    const user = userEvent.setup();
    const { container } = render(<Panel />);

    await user.click(screen.getByRole('tab', { name: 'Journal' }));
    expect(screen.getByRole('log', { name: 'Journal de la partie' })).toHaveTextContent(
      'Gobelin se déplace en A1.',
    );
    await expectNoAxeViolations(container);
  });
});
