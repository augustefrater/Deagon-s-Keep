import type { TokenView } from '@dragons-keep/api-client';

/** Pion affichable. `hiddenFromPlayers` n'existe que dans la projection MJ. */
export type MapToken = TokenView & { hiddenFromPlayers?: boolean };
