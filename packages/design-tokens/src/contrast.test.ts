import { describe, expect, it } from 'vitest';

import { contrastRatio } from './contrast.ts';
import { toCssVariables, toHighContrastStylesheet } from './css.ts';
import { color, highContrastColor } from './tokens.ts';

const TEXT = 4.5; // WCAG 1.4.3
const UI = 3; // WCAG 1.4.11

const backgrounds = {
  canvas: color.bg.canvas,
  surface: color.bg.surface,
  raised: color.bg.raised,
  hover: color.bg.hover,
  header: color.bg.header,
};

describe('contrastRatio', () => {
  it('donne 21:1 pour le noir sur blanc et 1:1 pour une couleur sur elle-même', () => {
    expect(contrastRatio('#000000', '#FFFFFF')).toBeCloseTo(21, 5);
    expect(contrastRatio('#7186B8', '#7186B8')).toBeCloseTo(1, 5);
  });

  it('refuse une couleur mal formée', () => {
    expect(() => contrastRatio('jaune', '#000000')).toThrow(/Couleur invalide/);
  });
});

describe('jetons de couleur : WCAG 2.2 AA', () => {
  const textColors = {
    'text.primary': color.text.primary,
    'text.secondary': color.text.secondary,
    'text.danger': color.text.danger,
    'text.success': color.text.success,
    'accent.default (lien)': color.accent.default,
  };

  for (const [textName, text] of Object.entries(textColors)) {
    for (const [bgName, bg] of Object.entries(backgrounds)) {
      it(`${textName} sur bg.${bgName} atteint ${TEXT}:1`, () => {
        expect(contrastRatio(text, bg)).toBeGreaterThanOrEqual(TEXT);
      });
    }
  }

  for (const [name, accent] of Object.entries(color.accent)) {
    it(`text.onAccent sur accent.${name} atteint ${TEXT}:1`, () => {
      expect(contrastRatio(color.text.onAccent, accent)).toBeGreaterThanOrEqual(TEXT);
    });
  }

  for (const [bgName, bg] of Object.entries(backgrounds)) {
    it(`focus.ring se distingue de bg.${bgName} (${UI}:1)`, () => {
      expect(contrastRatio(color.focus.ring, bg)).toBeGreaterThanOrEqual(UI);
    });
  }

  // Les champs de formulaire sont posés sur canvas, surface ou raised, jamais sur hover
  for (const bgName of ['canvas', 'surface', 'raised'] as const) {
    it(`border.strong se distingue de bg.${bgName} (${UI}:1)`, () => {
      expect(contrastRatio(color.border.strong, backgrounds[bgName])).toBeGreaterThanOrEqual(UI);
    });
  }
});

describe('toCssVariables', () => {
  it('préfixe et aplatit les chemins des jetons', () => {
    const variables = toCssVariables();
    expect(variables['--dk-color-bg-surface']).toBe(color.bg.surface);
    expect(variables['--dk-color-focus-ring']).toBe(color.focus.ring);
    expect(variables['--dk-font-size-md']).toBe('1rem');
  });

  it('convertit les clés en kebab-case', () => {
    const variables = toCssVariables();
    expect(variables['--dk-color-text-on-accent']).toBe(color.text.onAccent);
    expect(variables['--dk-size-touch-target']).toBe('2.75rem');
    expect(variables['--dk-font-line-height-body']).toBe('1.5');
    expect(Object.keys(variables).filter((name) => /[A-Z]/.test(name))).toEqual([]);
  });
});

describe('contraste renforcé : WCAG 1.4.6 (AAA)', () => {
  const ENHANCED = 7;
  const hc = highContrastColor;
  const hcBackgrounds = Object.entries(hc.bg);
  const hcTexts = {
    'text.primary': hc.text.primary,
    'text.secondary': hc.text.secondary,
    'text.danger': hc.text.danger,
    'text.success': hc.text.success,
    'accent.default (lien)': hc.accent.default,
  };

  for (const [textName, text] of Object.entries(hcTexts)) {
    for (const [bgName, bg] of hcBackgrounds) {
      it(`${textName} sur bg.${bgName} atteint ${ENHANCED}:1`, () => {
        expect(contrastRatio(text, bg)).toBeGreaterThanOrEqual(ENHANCED);
      });
    }
  }

  for (const [name, accent] of Object.entries(hc.accent)) {
    it(`text.onAccent sur accent.${name} atteint ${ENHANCED}:1`, () => {
      expect(contrastRatio(hc.text.onAccent, accent)).toBeGreaterThanOrEqual(ENHANCED);
    });
  }

  for (const [bgName, bg] of hcBackgrounds) {
    it(`focus.ring et border.strong se distinguent nettement de bg.${bgName} (4,5:1)`, () => {
      expect(contrastRatio(hc.focus.ring, bg)).toBeGreaterThanOrEqual(TEXT);
      expect(contrastRatio(hc.border.strong, bg)).toBeGreaterThanOrEqual(TEXT);
    });
  }

  it('surcharge exactement les variables de couleur de la charte', () => {
    const css = toHighContrastStylesheet();
    const names = [...css.matchAll(/(--dk-[\w-]+):/g)].map(([, name]) => name);
    const colorNames = Object.keys(toCssVariables()).filter((name) =>
      name.startsWith('--dk-color-'),
    );
    expect(css.startsWith(':root[data-high-contrast] {')).toBe(true);
    expect(names.sort()).toEqual(colorNames.sort());
  });
});
