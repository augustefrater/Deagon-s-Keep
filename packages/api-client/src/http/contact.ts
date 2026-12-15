import type { ApiClient } from './api-client.ts';

/** Sujets du formulaire « Nous contacter » (clés envoyées au serveur). */
export type ContactTopic =
  'question' | 'bug' | 'accessibility' | 'account' | 'suggestion' | 'other';

export interface ContactRequest {
  name: string;
  email: string;
  topic: ContactTopic;
  message: string;
}

/**
 * Envoi d'un message à l'équipe depuis le site. Route publique : un visiteur sans compte
 * peut écrire. `POST /api/contact` n'existe pas encore côté serveur (réponse 404).
 */
export function createContactApi(api: ApiClient) {
  return {
    send: (request: ContactRequest) => api.post<void>('/api/contact', request),
  };
}

export type ContactApi = ReturnType<typeof createContactApi>;
