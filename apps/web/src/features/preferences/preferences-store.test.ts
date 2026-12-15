import { describe, expect, it } from 'vitest';

import {
  applyPreferences,
  defaultPreferences,
  PREFERENCES_STORAGE_KEY,
  preferencesStore,
  readStoredPreferences,
  resetPreferences,
  setPreference,
} from './preferences-store';

describe('réglages d’affichage', () => {
  it('pose l’attribut data-* sur <html> et conserve le réglage', () => {
    setPreference('highContrast', true);

    expect(document.documentElement).toHaveAttribute('data-high-contrast');
    expect(JSON.parse(localStorage.getItem(PREFERENCES_STORAGE_KEY)!)).toMatchObject({
      highContrast: true,
    });

    setPreference('highContrast', false);
    expect(document.documentElement).not.toHaveAttribute('data-high-contrast');
  });

  it('rétablit tous les réglages par défaut', () => {
    setPreference('boldText', true);
    setPreference('underlineLinks', true);

    resetPreferences();

    expect(preferencesStore.getState()).toEqual(defaultPreferences);
    expect(document.documentElement).not.toHaveAttribute('data-bold-text');
  });

  it('ignore une valeur conservée illisible ou inconnue', () => {
    localStorage.setItem(PREFERENCES_STORAGE_KEY, '{pas du json');
    expect(readStoredPreferences()).toEqual(defaultPreferences);

    localStorage.setItem(
      PREFERENCES_STORAGE_KEY,
      JSON.stringify({ textSpacing: true, boldText: 'oui', fontSize: 2 }),
    );
    expect(readStoredPreferences()).toEqual({ ...defaultPreferences, textSpacing: true });
  });

  it('nomme les attributs en kebab-case', () => {
    const root = document.createElement('div');
    applyPreferences({ ...defaultPreferences, reduceMotion: true, strongFocus: true }, root);
    expect(root.getAttributeNames().sort()).toEqual(['data-reduce-motion', 'data-strong-focus']);
  });
});
