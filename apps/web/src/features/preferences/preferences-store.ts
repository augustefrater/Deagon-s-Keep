import { createStore, useStore } from 'zustand';

/**
 * Réglages d'affichage de la page Paramètres. Chacun pose un attribut `data-*` sur `<html>`
 * (`boldText` → `data-bold-text`), lu par la feuille globale. La taille du texte n'en fait
 * pas partie : le zoom du navigateur s'en charge, et toutes les tailles sont en rem.
 */
export const preferenceKeys = [
  'boldText',
  'simpleHeadings',
  'textSpacing',
  'highContrast',
  'underlineLinks',
  'reduceMotion',
  'strongFocus',
] as const;

export type Preference = (typeof preferenceKeys)[number];
export type Preferences = Record<Preference, boolean>;

export const defaultPreferences: Preferences = {
  boldText: false,
  simpleHeadings: false,
  textSpacing: false,
  highContrast: false,
  underlineLinks: false,
  reduceMotion: false,
  strongFocus: false,
};

/** Conservés sur l'appareil : le serveur n'a pas (encore) de route pour les préférences. */
export const PREFERENCES_STORAGE_KEY = 'dk.preferences';

/** Lit les réglages conservés ; une valeur illisible ou inconnue est ignorée. */
export function readStoredPreferences(): Preferences {
  let stored: unknown;
  try {
    stored = JSON.parse(localStorage.getItem(PREFERENCES_STORAGE_KEY) ?? '{}');
  } catch {
    return { ...defaultPreferences };
  }
  const preferences = { ...defaultPreferences };
  if (stored && typeof stored === 'object') {
    for (const key of preferenceKeys) {
      const value = (stored as Record<string, unknown>)[key];
      if (typeof value === 'boolean') preferences[key] = value;
    }
  }
  return preferences;
}

const attributeName = (key: Preference) =>
  `data-${key.replace(/[A-Z]/g, (letter) => `-${letter.toLowerCase()}`)}`;

/** Pose ou retire les attributs `data-*` correspondant aux réglages actifs. */
export function applyPreferences(preferences: Preferences, root = document.documentElement) {
  for (const key of preferenceKeys) root.toggleAttribute(attributeName(key), preferences[key]);
}

export const preferencesStore = createStore<Preferences>(() => readStoredPreferences());

preferencesStore.subscribe((preferences) => {
  applyPreferences(preferences);
  try {
    localStorage.setItem(PREFERENCES_STORAGE_KEY, JSON.stringify(preferences));
  } catch {
    // Stockage plein ou interdit (navigation privée) : le réglage vaut pour cette visite
  }
});

/**
 * À appeler avant le premier rendu (main.tsx) : applique les réglages sans flash, puis suit
 * les changements faits dans un autre onglet.
 */
export function initPreferences() {
  applyPreferences(preferencesStore.getState());
  window.addEventListener('storage', (event) => {
    if (event.key === PREFERENCES_STORAGE_KEY) preferencesStore.setState(readStoredPreferences());
  });
}

export function setPreference(key: Preference, value: boolean) {
  preferencesStore.setState({ [key]: value });
}

export function resetPreferences() {
  preferencesStore.setState({ ...defaultPreferences });
}

export function usePreference(key: Preference): boolean {
  return useStore(preferencesStore, (state) => state[key]);
}

export function usePreferences(): Preferences {
  return useStore(preferencesStore);
}

/** Réinitialise le module entre deux tests. */
export function resetPreferencesForTests() {
  preferencesStore.setState({ ...defaultPreferences }, true);
  localStorage.removeItem(PREFERENCES_STORAGE_KEY);
}
