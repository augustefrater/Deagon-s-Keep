/**
 * Contrat temps réel entre le hub SignalR `GameHub` et les clients (ADR-005).
 *
 * Le client JavaScript ne profite pas du typage de `Hub<IGameClient>` : ces types sont écrits
 * à la main et doivent rester alignés avec `IGameClient.cs` et la page « Synchronisation des
 * vues » de la documentation technique. Les messages ci-dessous sont un premier jeu, à étendre.
 *
 * Règle de sécurité : la vue joueurs ne reçoit que des types `Players*`. Le filtrage est fait
 * par le serveur avant l'envoi ; le front ne filtre jamais une donnée cachée qu'il aurait reçue.
 */

export const Audience = {
  GameMaster: 'GameMaster',
  Players: 'Players',
} as const;
export type Audience = (typeof Audience)[keyof typeof Audience];

/** Méthodes du hub appelées par le client */
export const HubMethod = {
  JoinSession: 'JoinSession',
} as const;

/** Tout message diffusé porte un numéro de séquence par campagne (ADR-005, 7.3). */
export interface Sequenced {
  sequence: number;
}

/** Pion tel que la vue joueurs le voit : uniquement ce qui est visible. */
export interface TokenView {
  id: string;
  name: string;
  x: number;
  y: number;
}

/** Pion tel que le MJ le voit : inclut ce qui est caché aux joueurs. */
export interface GameMasterTokenView extends TokenView {
  hiddenFromPlayers: boolean;
}

export interface PlayersSnapshot extends Sequenced {
  campaignId: string;
  tokens: TokenView[];
}

export interface GameMasterSnapshot extends Sequenced {
  campaignId: string;
  tokens: GameMasterTokenView[];
}

export type SnapshotFor<A extends Audience> = A extends typeof Audience.GameMaster
  ? GameMasterSnapshot
  : PlayersSnapshot;

export interface TokenMovedMessage extends Sequenced {
  tokenId: string;
  x: number;
  y: number;
}

/** Pion retiré de la vue : supprimé, ou passé sous le brouillard pour les joueurs. */
export interface TokenRemovedMessage extends Sequenced {
  tokenId: string;
}

/** Messages poussés par le serveur, indexés par le nom de méthode de `IGameClient`. */
export interface ServerMessages {
  TokenMoved: TokenMovedMessage;
  TokenRemoved: TokenRemovedMessage;
}

export const serverMessageNames = [
  'TokenMoved',
  'TokenRemoved',
] as const satisfies readonly (keyof ServerMessages)[];

export type ServerEvent = {
  [K in keyof ServerMessages]: { type: K; message: ServerMessages[K] };
}[keyof ServerMessages];
