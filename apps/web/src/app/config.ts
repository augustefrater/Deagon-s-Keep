const apiBaseUrl = (import.meta.env.VITE_API_BASE_URL ?? '').replace(/\/$/, '');

export const config = {
  apiBaseUrl,
  /** Chemin du hub SignalR `GameHub` : à garder aligné avec `MapHub<GameHub>` côté serveur. */
  gameHubUrl: `${apiBaseUrl}/hubs/game`,
} as const;
