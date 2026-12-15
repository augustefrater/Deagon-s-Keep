import { createContactApi } from '@dragons-keep/api-client';
import { useState } from 'react';
import { Form, Link } from 'react-aria-components';

import { paths } from '@/app/paths';
import { FormAlert } from '@/features/auth/AuthCard';
import { formText } from '@/features/auth/auth-errors';
import { useAuth } from '@/features/auth/auth-store';
import { validateEmail } from '@/features/auth/validators';
import {
  contactTopics,
  describeContactError,
  validateContactMessage,
} from '@/features/help/contact-form';
import { PageHeading } from '@/shared/a11y/PageHeading';
import { api } from '@/shared/api/api';
import { Button } from '@/shared/ui/Button';
import { Select } from '@/shared/ui/Select';
import { TextAreaField } from '@/shared/ui/TextAreaField';
import { TextField } from '@/shared/ui/TextField';

const contactApi = createContactApi(api);

/**
 * Page « Nous contacter » : le message est envoyé depuis le site, sans passer par la
 * messagerie de l'utilisateur. La route serveur n'existe pas encore : l'erreur le dit.
 */
export function ContactPage() {
  const account = useAuth((state) => state.account);
  const [topic, setTopic] = useState<keyof typeof contactTopics>('question');
  const [pending, setPending] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [sent, setSent] = useState('');
  const [message, setMessage] = useState('');

  return (
    <div className="dk-stack dk-page dk-page--narrow">
      <PageHeading>Nous contacter</PageHeading>
      {/* À retirer quand le serveur aura la route POST /api/contact */}
      <p className="dk-notice dk-notice--danger">
        <strong>Page en construction :</strong> l’envoi de messages n’est pas encore disponible. Le
        formulaire est prêt, mais votre message ne nous parviendra pas pour le moment.
      </p>
      <p>
        Une question, un problème ou une idée ? Écrivez-nous, nous répondons par email. Avant cela,
        la <Link href={paths.faq()}>foire aux questions</Link> a peut-être déjà la réponse.
      </p>

      <Form
        className="dk-panel dk-stack"
        aria-label="Message à l’équipe"
        onSubmit={(event) => {
          event.preventDefault();
          const data = new FormData(event.currentTarget);
          setPending(true);
          setError(null);
          setSent('');
          contactApi
            .send({
              name: formText(data, 'name').trim(),
              email: formText(data, 'email').trim(),
              topic,
              message: message.trim(),
            })
            .then(() => {
              // Le nom et l'email restent remplis, seul le message est vidé
              setMessage('');
              setSent('Message envoyé. Nous vous répondrons par email.');
            })
            .catch((reason: unknown) => setError(describeContactError(reason)))
            .finally(() => setPending(false));
        }}
      >
        <p className="dk-field__description">Tous les champs sont obligatoires.</p>
        <FormAlert message={error} />
        <TextField
          label="Votre nom"
          name="name"
          autoComplete="name"
          defaultValue={account?.displayName}
          isRequired
          validate={(value) => (value.trim() ? null : 'Saisissez votre nom.')}
        />
        <TextField
          label="Votre adresse email"
          description="Pour que nous puissions vous répondre."
          name="email"
          type="email"
          autoComplete="email"
          defaultValue={account?.email}
          isRequired
          validate={validateEmail}
        />
        <Select label="Sujet" options={contactTopics} value={topic} onChange={setTopic} />
        <TextAreaField
          label="Message"
          description="Pour un problème, dites ce que vous faisiez et ce qui s’est passé."
          name="message"
          value={message}
          onChange={setMessage}
          isRequired
          validate={validateContactMessage}
        />
        <div className="dk-row">
          <Button type="submit" variant="secondary" isPending={pending}>
            Envoyer le message
          </Button>
          <p role="status" className="dk-form-success">
            {sent}
          </p>
        </div>
      </Form>
    </div>
  );
}
