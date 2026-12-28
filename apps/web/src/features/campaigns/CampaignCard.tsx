import { Link } from 'react-router';

import { paths } from '@/app/paths';

import { roleLabels, systemLabels, type CampaignSummary } from './campaign-types';

const dateFormat = new Intl.DateTimeFormat('fr-FR', { dateStyle: 'long' });

/**
 * Vignette de campagne (maquette : image carrée, nom dessous). Sans illustration, la vignette
 * affiche l'initiale sur un fond décoratif. Toute la carte est un seul lien.
 */
export function CampaignCard({ campaign }: { campaign: CampaignSummary }) {
  const target =
    campaign.role === 'gm' ? paths.dashboard(campaign.id) : paths.playerView(campaign.id);

  return (
    <Link to={target} className="dk-campaign-card">
      <span className="dk-campaign-card__cover" aria-hidden="true">
        {campaign.coverUrl ? (
          <img src={campaign.coverUrl} alt="" width={480} height={480} loading="lazy" />
        ) : (
          campaign.name.replace(/^(L'|L’|La |Le |Les )/, '').charAt(0)
        )}
      </span>
      <span className="dk-campaign-card__name">{campaign.name}</span>
      {/* Séparateurs lus dans le nom accessible du lien, invisibles à l'écran */}
      <span className="dk-visually-hidden">.</span>{' '}
      <span className="dk-campaign-card__meta">
        {systemLabels[campaign.system]} · {roleLabels[campaign.role]} ·{' '}
        {campaign.playerCount > 1 ? `${campaign.playerCount} joueurs` : '1 joueur'}
      </span>
      <span className="dk-visually-hidden">.</span>{' '}
      <span className="dk-campaign-card__meta">
        {campaign.lastPlayedAt
          ? `Dernière partie le ${dateFormat.format(new Date(campaign.lastPlayedAt))}`
          : 'Pas encore jouée'}
      </span>
    </Link>
  );
}
