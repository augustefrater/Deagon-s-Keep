import { HubConnectionBuilder, LogLevel } from '@microsoft/signalr';

/**
 * Sous-ensemble de `HubConnection` utilisé par la synchronisation.
 * Les tests le remplacent par une fausse connexion, sans réseau.
 */
export interface RealtimeConnection {
  start(): Promise<void>;
  stop(): Promise<void>;
  invoke<T = unknown>(methodName: string, ...args: unknown[]): Promise<T>;
  on(methodName: string, handler: (...args: never[]) => void): void;
  off(methodName: string, handler: (...args: never[]) => void): void;
  onreconnecting(callback: (error?: Error) => void): void;
  onreconnected(callback: (connectionId?: string) => void): void;
  onclose(callback: (error?: Error) => void): void;
}

export interface HubConnectionOptions {
  logLevel?: LogLevel;
}

/** Délais entre deux tentatives de reconnexion, en millisecondes. */
export const RECONNECT_DELAYS_MS = [0, 2_000, 5_000, 10_000, 30_000];

/**
 * Crée la connexion au hub de jeu.
 *
 * - Transport : WebSocket, repli automatique SSE puis long polling (comportement par défaut).
 * - Authentification : cookie ASP.NET Identity, envoyé grâce à `withCredentials`.
 * - Reconnexion automatique, mais **sans** reconnexion avec état (`withStatefulReconnect`) :
 *   elle reste désactivée côté serveur et client (ADR-005, CVE-2026-56170).
 */
export function createHubConnection(
  url: string,
  { logLevel = LogLevel.Warning }: HubConnectionOptions = {},
): RealtimeConnection {
  return new HubConnectionBuilder()
    .withUrl(url, { withCredentials: true })
    .withAutomaticReconnect(RECONNECT_DELAYS_MS)
    .configureLogging(logLevel)
    .build();
}
