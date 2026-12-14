import { useLocation } from 'react-router';

import { paths } from '@/app/paths';

/**
 * Page à rouvrir après la connexion : celle d'où vient la redirection (`state.from`), sinon
 * la liste des campagnes. Seuls les chemins internes sont acceptés, pour éviter une redirection ouverte.
 */
export function useRedirectTarget() {
  const location = useLocation();
  const from = (location.state as { from?: string } | null)?.from;
  return from?.startsWith('/') && !from.startsWith('//') ? from : paths.campaigns();
}
