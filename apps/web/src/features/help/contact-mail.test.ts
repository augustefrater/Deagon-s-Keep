import { describe, expect, it } from 'vitest';

import { buildContactMailto, validateContactMessage } from './contact-mail';

describe('buildContactMailto', () => {
  it('pré-remplit le sujet et le corps, encodés pour une URL', () => {
    const url = buildContactMailto('contact@exemple.fr', {
      name: ' Ysolde ',
      email: 'ysolde@exemple.fr',
      topic: 'bug',
      message: 'La carte ne charge pas & reste noire.\n',
    });

    const parsed = new URL(url);
    expect(parsed.protocol).toBe('mailto:');
    expect(parsed.pathname).toBe('contact@exemple.fr');
    expect(url).not.toContain('+');
    expect(decodeURIComponent(url.split('subject=')[1]!.split('&')[0]!)).toBe(
      "[Dragon's Keep] Problème technique",
    );
    expect(decodeURIComponent(url.split('body=')[1]!)).toBe(
      'La carte ne charge pas & reste noire.\n\n--\nYsolde <ysolde@exemple.fr>',
    );
  });
});

describe('validateContactMessage', () => {
  it('exige un message d’au moins 10 caractères et dit combien il en manque', () => {
    expect(validateContactMessage('   ')).toBe('Écrivez votre message.');
    expect(validateContactMessage('Bonjour')).toMatch(/au moins 10 caractères \(7 pour/);
    expect(validateContactMessage('Bonjour à vous')).toBeNull();
  });
});
