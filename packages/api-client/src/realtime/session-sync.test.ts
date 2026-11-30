import { describe, expect, it, vi } from 'vitest';

import { Audience, type PlayersSnapshot, type ServerEvent } from './contract.ts';
import { createSessionSync, type SyncStatus } from './session-sync.ts';
import { FakeConnection } from './testing.ts';

function snapshot(sequence: number): PlayersSnapshot {
  return { campaignId: 'c1', sequence, tokens: [] };
}

function deferred<T>() {
  let resolve!: (value: T) => void;
  const promise = new Promise<T>((r) => (resolve = r));
  return { promise, resolve };
}

function setup() {
  const connection = new FakeConnection();
  const snapshots: PlayersSnapshot[] = [];
  const events: ServerEvent[] = [];
  const statuses: SyncStatus[] = [];
  const onError = vi.fn();
  const sync = createSessionSync({
    connection,
    campaignId: 'c1',
    audience: Audience.Players,
    onSnapshot: (s) => snapshots.push(s),
    onEvent: (e) => events.push(e),
    onStatusChange: (s) => statuses.push(s),
    onError,
  });
  return { connection, sync, snapshots, events, statuses, onError };
}

describe('createSessionSync', () => {
  it('rejoint la session avec l’audience demandée et applique l’instantané', async () => {
    const { connection, sync, snapshots, statuses } = setup();
    connection.invokeResult = () => Promise.resolve(snapshot(10));

    await sync.start();

    expect(connection.invocations).toEqual([
      { method: 'JoinSession', args: ['c1', Audience.Players] },
    ]);
    expect(snapshots).toEqual([snapshot(10)]);
    expect(statuses).toEqual(['connecting', 'joining', 'live']);
  });

  it('ignore les messages déjà couverts par l’instantané', async () => {
    const { connection, sync, events } = setup();
    connection.invokeResult = () => Promise.resolve(snapshot(10));
    await sync.start();

    connection.emit('TokenMoved', { sequence: 9, tokenId: 't1', x: 1, y: 1 });
    connection.emit('TokenMoved', { sequence: 10, tokenId: 't1', x: 2, y: 2 });
    connection.emit('TokenMoved', { sequence: 11, tokenId: 't1', x: 3, y: 3 });

    expect(events.map((e) => e.message.sequence)).toEqual([11]);
  });

  it('met en attente les messages reçus pendant JoinSession, puis les applique dans l’ordre', async () => {
    const { connection, sync, events } = setup();
    const join = deferred<PlayersSnapshot>();
    connection.invokeResult = () => join.promise;

    const started = sync.start();
    await Promise.resolve();
    connection.emit('TokenRemoved', { sequence: 7, tokenId: 't2' });
    connection.emit('TokenMoved', { sequence: 6, tokenId: 't1', x: 0, y: 0 });
    connection.emit('TokenMoved', { sequence: 4, tokenId: 't1', x: 9, y: 9 });
    expect(events).toEqual([]);

    join.resolve(snapshot(5));
    await started;

    expect(events.map((e) => [e.type, e.message.sequence])).toEqual([
      ['TokenMoved', 6],
      ['TokenRemoved', 7],
    ]);
  });

  it('rappelle JoinSession après une reconnexion et repart du nouvel instantané', async () => {
    const { connection, sync, snapshots, statuses, events } = setup();
    let sequence = 3;
    connection.invokeResult = () => Promise.resolve(snapshot(sequence));
    await sync.start();

    connection.simulateReconnecting();
    sequence = 20;
    connection.simulateReconnected();
    await vi.waitFor(() => expect(snapshots).toHaveLength(2));

    expect(connection.invocations).toHaveLength(2);
    expect(statuses.slice(-3)).toEqual(['reconnecting', 'joining', 'live']);

    connection.emit('TokenMoved', { sequence: 15, tokenId: 't1', x: 1, y: 1 });
    expect(events).toEqual([]);
  });

  it('signale la déconnexion définitive', async () => {
    const { connection, sync, statuses, onError } = setup();
    connection.invokeResult = () => Promise.resolve(snapshot(1));
    await sync.start();

    const error = new Error('serveur injoignable');
    connection.simulateClose(error);

    expect(statuses.at(-1)).toBe('disconnected');
    expect(onError).toHaveBeenCalledWith(error);
  });

  it('signale un refus d’accès à la session', async () => {
    const { connection, sync, statuses, onError } = setup();
    const refusal = new Error('Accès refusé.');
    connection.invokeResult = () => Promise.reject(refusal);

    await sync.start();

    expect(statuses.at(-1)).toBe('disconnected');
    expect(onError).toHaveBeenCalledWith(refusal);
  });

  it('ne signale plus rien après l’arrêt, même si la connexion échoue ensuite', async () => {
    const { connection, sync, statuses, onError } = setup();
    let failStart!: (error: Error) => void;
    connection.startResult = () => new Promise((_, reject) => (failStart = reject));

    const started = sync.start();
    await sync.stop();
    failStart(new Error('Not Found'));
    await started;

    expect(statuses).toEqual(['connecting', 'idle']);
    expect(onError).not.toHaveBeenCalled();
  });

  it('se désabonne de tous les messages à l’arrêt', async () => {
    const { connection, sync, statuses } = setup();
    connection.invokeResult = () => Promise.resolve(snapshot(1));
    await sync.start();
    expect(connection.listenerCount('TokenMoved')).toBe(1);

    await sync.stop();

    expect(connection.listenerCount('TokenMoved')).toBe(0);
    expect(connection.started).toBe(false);
    expect(statuses.at(-1)).toBe('idle');
  });
});
