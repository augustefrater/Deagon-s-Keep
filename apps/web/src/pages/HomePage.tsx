import { useState } from 'react';
import { Form } from 'react-aria-components';
import { useNavigate } from 'react-router';

import { paths } from '@/app/paths';
import { PageHeading } from '@/shared/a11y/PageHeading';
import { Button } from '@/shared/ui/Button';
import { TextField } from '@/shared/ui/TextField';

export function HomePage() {
  const navigate = useNavigate();
  const [campaignId, setCampaignId] = useState('');

  return (
    <div className="dk-stack">
      <PageHeading>Bienvenue à la table</PageHeading>
      <p>Ouvrez une campagne pour préparer la partie et afficher la vue des joueurs.</p>

      <Form
        className="dk-panel dk-stack"
        aria-label="Ouvrir une campagne"
        onSubmit={(event) => {
          event.preventDefault();
          void navigate(paths.gameMaster(campaignId.trim()));
        }}
      >
        <TextField
          label="Identifiant de la campagne"
          description="Par exemple : demo"
          isRequired
          value={campaignId}
          onChange={setCampaignId}
          validate={(value) => (value.trim() ? null : 'Saisissez un identifiant de campagne.')}
        />
        <div className="dk-row">
          <Button type="submit">Ouvrir la vue MJ</Button>
        </div>
      </Form>
    </div>
  );
}
