import { render, screen } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { describe, expect, it } from 'vitest';

import { AnnouncerProvider, useAnnounce } from './Announcer';

function RollButton() {
  const announce = useAnnounce();
  return (
    <>
      <button type="button" onClick={() => announce('Jet de 1d20 : 17')}>
        Lancer
      </button>
      <button type="button" onClick={() => announce('Le gobelin est à terre', 'assertive')}>
        Frapper
      </button>
    </>
  );
}

describe('AnnouncerProvider', () => {
  it('écrit les annonces dans les régions aria-live', async () => {
    const user = userEvent.setup();
    const { container } = render(
      <AnnouncerProvider>
        <RollButton />
      </AnnouncerProvider>,
    );
    const polite = container.querySelector('[aria-live="polite"]');
    const assertive = container.querySelector('[aria-live="assertive"]');

    await user.click(screen.getByRole('button', { name: 'Lancer' }));
    await user.click(screen.getByRole('button', { name: 'Frapper' }));

    expect(polite).toHaveTextContent('Jet de 1d20 : 17');
    expect(assertive).toHaveTextContent('Le gobelin est à terre');
  });

  it('remplace le nœud pour annoncer deux fois le même message', async () => {
    const user = userEvent.setup();
    const { container } = render(
      <AnnouncerProvider>
        <RollButton />
      </AnnouncerProvider>,
    );
    const button = screen.getByRole('button', { name: 'Lancer' });

    await user.click(button);
    const first = container.querySelector('[aria-live="polite"] span');
    await user.click(button);
    const second = container.querySelector('[aria-live="polite"] span');

    expect(second).toHaveTextContent('Jet de 1d20 : 17');
    expect(second).not.toBe(first);
  });

  it('refuse d’être utilisé hors du fournisseur', () => {
    expect(() => render(<RollButton />)).toThrow(/AnnouncerProvider/);
  });
});
