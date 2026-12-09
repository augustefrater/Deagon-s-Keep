import { describe, expect, it } from 'vitest';

import { validateEmail, validateNewPassword } from './validators';

describe('validation des formulaires de compte', () => {
  it('explique comment corriger une adresse email', () => {
    expect(validateEmail('')).toBe('Saisissez votre adresse email.');
    expect(validateEmail('ysolde')).toMatch(/par exemple nom@exemple\.fr/);
    expect(validateEmail(' ysolde@exemple.fr ')).toBeNull();
  });

  it('impose la longueur minimale du serveur au mot de passe', () => {
    expect(validateNewPassword('abc')).toBe(
      "Le mot de passe doit contenir au moins 8 caractères (3 pour l'instant).",
    );
    expect(validateNewPassword('motdepasse')).toBeNull();
  });
});
