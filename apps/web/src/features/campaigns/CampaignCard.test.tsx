import { render } from '@testing-library/react';
import { MemoryRouter } from 'react-router';
import { describe, expect, it } from 'vitest';

import type { CampaignSummary } from './campaign-types';
import { CampaignCard } from './CampaignCard';

const campaign: CampaignSummary = {
  id: 'c1',
  name: 'La Crypte',
  system: 'dnd2024',
  role: 'gm',
  playerCount: 1,
  lastPlayedAt: null,
  createdAt: '2026-01-01',
};

function renderCover(coverUrl?: string) {
  const { container } = render(
    <MemoryRouter>
      <CampaignCard campaign={{ ...campaign, coverUrl }} />
    </MemoryRouter>,
  );
  return container.querySelector('.dk-campaign-card__cover')!;
}

describe('CampaignCard', () => {
  it('affiche l’illustration, décorative', () => {
    const image = renderCover('/crypte.webp').querySelector('img');
    expect(image).toHaveAttribute('src', '/crypte.webp');
    expect(image).toHaveAttribute('alt', '');
  });

  it('affiche l’initiale quand la campagne n’a pas d’illustration', () => {
    expect(renderCover()).toHaveTextContent('C');
  });
});
