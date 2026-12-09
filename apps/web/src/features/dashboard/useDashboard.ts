import { useParams } from 'react-router';

import { getDemoDashboard } from './demo-dashboard';

/** Données du tableau de bord de la campagne courante (démonstration pour l'instant). */
export function useDashboard() {
  const { campaignId = '' } = useParams();
  return { campaignId, data: getDemoDashboard(campaignId) };
}
