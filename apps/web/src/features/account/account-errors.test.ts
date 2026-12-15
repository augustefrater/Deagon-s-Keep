import { ApiError } from '@dragons-keep/api-client';
import { describe, expect, it } from 'vitest';

import { describeAccountError } from './account-errors';

const problem = (errors: Record<string, string[]>) => new ApiError(400, { status: 400, errors });

describe('describeAccountError', () => {
  it('rattache le mot de passe actuel refusé au bon champ', () => {
    expect(describeAccountError(problem({ currentPassword: ['x'] })).fields).toEqual({
      currentPassword: expect.stringContaining('Mot de passe actuel incorrect') as string,
    });
  });

  it('traduit les codes d’ASP.NET Identity', () => {
    const result = describeAccountError(
      problem({ DuplicateEmail: ['x'], PasswordTooShort: ['x'] }),
    );
    expect(result.fields).toEqual({
      newEmail: 'Un compte existe déjà avec cette adresse email.',
      newPassword: 'Le mot de passe doit contenir au moins 8 caractères.',
    });
    expect(result.form).toMatch(/corrigez les champs/);
  });

  it('distingue session expirée, refus et panne', () => {
    expect(describeAccountError(new ApiError(401)).form).toMatch(/session a expiré/);
    expect(describeAccountError(new ApiError(400)).form).toMatch(/refusée/);
    expect(describeAccountError(new TypeError('Failed to fetch')).form).toMatch(/ne répond pas/);
  });
});
