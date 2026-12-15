import { useState } from 'react';
import { Form, Link } from 'react-aria-components';

import { config } from '@/app/config';
import { paths } from '@/app/paths';
import { formText } from '@/features/auth/auth-errors';
import { useAuth } from '@/features/auth/auth-store';
import { validateEmail } from '@/features/auth/validators';
import {
  buildContactMailto,
  contactTopics,
  validateContactMessage,
  type ContactTopic,
} from '@/features/help/contact-mail';
import { PageHeading } from '@/shared/a11y/PageHeading';
import { openExternal } from '@/shared/browser/open-external';
import { Button } from '@/shared/ui/Button';
import { Select } from '@/shared/ui/Select';
import { TextAreaField } from '@/shared/ui/TextAreaField';
import { TextField } from '@/shared/ui/TextField';

/**
 * Page « Nous contacter ». Le serveur n'a pas de route d'envoi : le formulaire vérifie les
 * champs puis ouvre la messagerie de l'utilisateur avec un message pré-rempli. L'adresse
 * reste affichée en clair pour qui n'a pas de messagerie configurée.
 */
export function ContactPage() {
  const account = useAuth((state) => state.account);
  const [topic, setTopic] = useState<ContactTopic>('question');
  const [mailto, setMailto] = useState<string | null>(null);

  return (
    <div className="dk-stack dk-page dk-page--narrow">
      <PageHeading>Nous contacter</PageHeading>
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
          const url = buildContactMailto(config.contactEmail, {
            name: formText(data, 'name'),
            email: formText(data, 'email'),
            topic,
            message: formText(data, 'message'),
          });
          setMailto(url);
          openExternal(url);
        }}
      >
        <p className="dk-field__description">Tous les champs sont obligatoires.</p>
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
          isRequired
          validate={validateContactMessage}
        />
        <div className="dk-row">
          <Button type="submit" variant="secondary">
            Préparer le message
          </Button>
        </div>
        <div role="status">
          {mailto && (
            <p className="dk-form-success">
              Votre messagerie s’ouvre avec le message prêt à envoyer. Rien ne s’est ouvert ?{' '}
              <Link href={mailto}>Ouvrir le message</Link> ou écrivez directement à{' '}
              {config.contactEmail}.
            </p>
          )}
        </div>
      </Form>

      <section aria-labelledby="contact-direct">
        <h2 id="contact-direct">Écrire directement</h2>
        <p>
          Adresse de l’équipe :{' '}
          <Link href={`mailto:${config.contactEmail}`}>{config.contactEmail}</Link>
        </p>
      </section>
    </div>
  );
}
