import { createHubConnection, type RealtimeConnection } from '@dragons-keep/api-client';
import { createContext, use, type ReactNode } from 'react';

import { config } from '@/app/config';

type ConnectionFactory = () => RealtimeConnection;

const defaultFactory: ConnectionFactory = () => createHubConnection(config.gameHubUrl);

const RealtimeContext = createContext<ConnectionFactory>(defaultFactory);

/**
 * Fournit la fabrique de connexions SignalR. Les tests y injectent une `FakeConnection`
 * (`@dragons-keep/api-client/testing`) pour simuler le serveur sans réseau.
 */
export function RealtimeProvider({
  createConnection = defaultFactory,
  children,
}: {
  createConnection?: ConnectionFactory;
  children: ReactNode;
}) {
  return <RealtimeContext value={createConnection}>{children}</RealtimeContext>;
}

// eslint-disable-next-line react-refresh/only-export-components -- hook lié au fournisseur
export function useConnectionFactory(): ConnectionFactory {
  return use(RealtimeContext);
}
