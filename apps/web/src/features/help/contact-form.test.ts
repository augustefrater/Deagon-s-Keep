import { ApiError } from '@dragons-keep/api-client';
import { describe, expect, it } from 'vitest';

import { describeContactError, validateContactMessage } from './contact-form';

describe('validateContactMessage', () => {
  it('exige un message d’au moins 10 caractères et dit combien il en manque', () => {
    expect(validateContactMessage('   ')).toBe('Écrivez votre message.');
    expect(validateContactMessage('Bonjour')).toMatch(/au moins 10 caractères \(7 pour/);
    expect(validateContactMessage('Bonjour à vous')).toBeNull();
  });
});

describe('describeContactError', () => {
  it('signale que l’envoi n’existe pas encore côté serveur', () => {
    expect(describeContactError(new ApiError(404))).toMatch(/pas encore disponible/);
  });

  it('distingue refus, excès de messages et panne', () => {
    expect(describeContactError(new ApiError(400))).toMatch(/refusé/);
    expect(describeContactError(new ApiError(429))).toMatch(/Trop de messages/);
    expect(describeContactError(new TypeError('Failed to fetch'))).toMatch(/ne répond pas/);
  });
});
