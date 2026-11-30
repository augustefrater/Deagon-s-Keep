import type { RealtimeConnection } from './connection.ts';

type Handler = (...args: never[]) => void;

/**
 * Fausse connexion SignalR pour les tests (web, mobile, paquet).
 * Permet de simuler les messages du serveur et les coupures réseau.
 */
export class FakeConnection implements RealtimeConnection {
  readonly invocations: { method: string; args: unknown[] }[] = [];
  started = false;
  invokeResult: (method: string, args: unknown[]) => Promise<unknown> = () =>
    Promise.resolve(undefined);

  private readonly handlers = new Map<string, Set<Handler>>();
  private reconnecting: ((error?: Error) => void)[] = [];
  private reconnected: ((id?: string) => void)[] = [];
  private closed: ((error?: Error) => void)[] = [];

  /** Résultat de `start()` : à remplacer pour simuler un serveur lent ou injoignable. */
  startResult: () => Promise<void> = () => Promise.resolve();

  start() {
    this.started = true;
    return this.startResult();
  }

  stop() {
    this.started = false;
    return Promise.resolve();
  }

  invoke<T>(method: string, ...args: unknown[]): Promise<T> {
    this.invocations.push({ method, args });
    return this.invokeResult(method, args) as Promise<T>;
  }

  on(method: string, handler: Handler) {
    const set = this.handlers.get(method) ?? new Set();
    set.add(handler);
    this.handlers.set(method, set);
  }

  off(method: string, handler: Handler) {
    this.handlers.get(method)?.delete(handler);
  }

  onreconnecting(callback: (error?: Error) => void) {
    this.reconnecting.push(callback);
  }

  onreconnected(callback: (id?: string) => void) {
    this.reconnected.push(callback);
  }

  onclose(callback: (error?: Error) => void) {
    this.closed.push(callback);
  }

  /** Simule un message envoyé par le serveur. */
  emit(method: string, message: unknown) {
    this.handlers.get(method)?.forEach((handler) => {
      (handler as (message: unknown) => void)(message);
    });
  }

  listenerCount(method: string) {
    return this.handlers.get(method)?.size ?? 0;
  }

  simulateReconnecting() {
    this.reconnecting.forEach((callback) => callback());
  }

  simulateReconnected() {
    this.reconnected.forEach((callback) => callback('new-connection-id'));
  }

  simulateClose(error?: Error) {
    this.closed.forEach((callback) => callback(error));
  }
}
