const apiBaseUrl = (import.meta.env.VITE_API_BASE_URL ?? '').replace(/\/$/, '');

/** Adresse fictive (domaine réservé `.example`) tant que l'équipe n'a pas choisi la vraie. */
const DEFAULT_CONTACT_EMAIL = 'contact@dragons-keep.example';

/** Une variable vide (`VITE_CONTACT_EMAIL=` dans .env.local) compte comme absente. */
function readContactEmail(value: string | undefined): string {
  const email = value?.trim();
  return email !== undefined && email !== '' ? email : DEFAULT_CONTACT_EMAIL;
}

export const config = {
  apiBaseUrl,
  contactEmail: readContactEmail(import.meta.env.VITE_CONTACT_EMAIL),
  /** Chemin du hub SignalR `GameHub` : à garder aligné avec `MapHub<GameHub>` côté serveur. */
  gameHubUrl: `${apiBaseUrl}/hubs/game`,
} as const;
