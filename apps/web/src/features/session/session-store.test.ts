import { Audience } from '@dragons-keep/api-client';
import { describe, expect, it } from 'vitest';

import { createSessionStore } from './session-store';

const goblin = { id: 't1', name: 'Gobelin', x: 1, y: 1 };
const knight = { id: 't2', name: 'Chevalier', x: 4, y: 2 };

describe('createSessionStore', () => {
  it('remplace les pions à chaque instantané', () => {
    const store = createSessionStore<typeof Audience.Players>();
    store.getState().applySnapshot({ campaignId: 'c1', sequence: 1, tokens: [goblin, knight] });
    store.getState().applySnapshot({ campaignId: 'c1', sequence: 2, tokens: [knight] });

    expect(store.getState().tokens).toEqual({ t2: knight });
  });

  it('déplace un pion connu et ignore un pion inconnu', () => {
    const store = createSessionStore<typeof Audience.Players>();
    store.getState().applySnapshot({ campaignId: 'c1', sequence: 1, tokens: [goblin] });

    store.getState().applyEvent({
      type: 'TokenMoved',
      message: { sequence: 2, tokenId: 't1', x: 5, y: 6 },
    });
    store.getState().applyEvent({
      type: 'TokenMoved',
      message: { sequence: 3, tokenId: 'inconnu', x: 0, y: 0 },
    });

    expect(store.getState().tokens).toEqual({ t1: { ...goblin, x: 5, y: 6 } });
  });

  it('retire un pion', () => {
    const store = createSessionStore<typeof Audience.GameMaster>();
    store.getState().applySnapshot({
      campaignId: 'c1',
      sequence: 1,
      tokens: [{ ...goblin, hiddenFromPlayers: true }],
    });

    store.getState().applyEvent({ type: 'TokenRemoved', message: { sequence: 2, tokenId: 't1' } });

    expect(store.getState().tokens).toEqual({});
  });

  it('efface l’erreur quand la session redevient active', () => {
    const store = createSessionStore<typeof Audience.Players>();
    store.getState().setError(new Error('coupure'));
    expect(store.getState().error).toBe('coupure');

    store.getState().setStatus('live');

    expect(store.getState()).toMatchObject({ status: 'live', error: null });
  });
});

describe('journal de la partie', () => {
  it('raconte les déplacements et les retraits, du plus récent au plus ancien', () => {
    const store = createSessionStore<typeof Audience.Players>();
    store.getState().applySnapshot({ campaignId: 'c1', sequence: 1, tokens: [goblin, knight] });

    store.getState().applyEvent({
      type: 'TokenMoved',
      message: { sequence: 2, tokenId: 't1', x: 3, y: 1 },
    });
    store.getState().applyEvent({ type: 'TokenRemoved', message: { sequence: 3, tokenId: 't2' } });
    store.getState().applyEvent({ type: 'TokenRemoved', message: { sequence: 4, tokenId: 'x' } });

    expect(store.getState().log.map(({ id, text }) => [id, text])).toEqual([
      [3, 'Chevalier quitte la carte.'],
      [2, 'Gobelin se déplace en D2.'],
    ]);
  });
});
