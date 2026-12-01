import { render, screen, within } from '@testing-library/react';
import { describe, expect, it } from 'vitest';

import { expectNoAxeViolations } from '@/test/axe';

import { MapTextView } from './MapTextView';

describe('MapTextView', () => {
  it('liste les pions par ordre alphabétique avec leur case', () => {
    render(
      <MapTextView
        tokens={[
          { id: 't2', name: 'Gobelin 10', x: 3, y: 0 },
          { id: 't1', name: 'Gobelin 2', x: 0, y: 4 },
        ]}
      />,
    );

    const list = screen.getByRole('region', { name: 'Pions sur la carte' });
    const items = within(list).getAllByRole('listitem');
    expect(items.map((item) => item.textContent)).toEqual([
      'Gobelin 2, case A5',
      'Gobelin 10, case D1',
    ]);
  });

  it('signale au MJ les pions cachés aux joueurs', () => {
    render(
      <MapTextView
        tokens={[{ id: 't1', name: 'Assassin', x: 0, y: 0, hiddenFromPlayers: true }]}
      />,
    );

    expect(screen.getByText('Assassin, case A1 (caché aux joueurs)')).toBeInTheDocument();
  });

  it('indique une carte vide', () => {
    render(<MapTextView tokens={[]} />);

    expect(screen.getByText('Aucun pion visible.')).toBeInTheDocument();
  });

  it('ne présente aucune violation axe', async () => {
    const { container } = render(
      <MapTextView tokens={[{ id: 't1', name: 'Gobelin', x: 0, y: 0 }]} />,
    );

    await expectNoAxeViolations(container);
  });
});
