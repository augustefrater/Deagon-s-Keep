import { describe, expect, it, vi } from 'vitest';

import { createApiClient } from './api-client.ts';
import { createContactApi } from './contact.ts';

describe('createContactApi', () => {
  it('envoie le message en POST sur /api/contact', async () => {
    const fetchMock = vi
      .fn<typeof fetch>()
      .mockImplementation(() => Promise.resolve(new Response(null, { status: 204 })));
    const contact = createContactApi(createApiClient({ fetch: fetchMock }));

    await contact.send({ name: 'Ysolde', email: 'y@b.c', topic: 'bug', message: 'Carte noire.' });

    const [url, init] = fetchMock.mock.calls[0]!;
    expect([url, init?.method, init?.body]).toEqual([
      '/api/contact',
      'POST',
      '{"name":"Ysolde","email":"y@b.c","topic":"bug","message":"Carte noire."}',
    ]);
  });
});
