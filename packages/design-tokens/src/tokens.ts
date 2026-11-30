/**
 * Source unique de la charte graphique (bleu nuit et jaune).
 *
 * Les valeurs sont en TypeScript, et non en CSS, pour être partagées avec l'application mobile.
 * Le web les expose en variables CSS (voir `toCssVariables`).
 *
 * Règle : les composants n'utilisent que les jetons sémantiques (`color.bg.surface`...),
 * jamais la palette brute. Chaque couple texte/fond sémantique est vérifié par
 * `contrast.test.ts` (WCAG 2.2 AA : 4,5:1 pour le texte, 3:1 pour les éléments d'interface).
 *
 * Valeurs provisoires : à aligner sur la maquette Figma (les noms des jetons restent stables).
 */

export const palette = {
  night: {
    950: '#0A1224',
    900: '#101A33',
    800: '#18264A',
    700: '#22345F',
    600: '#2F4578',
    400: '#7186B8',
    200: '#B4C0DE',
    50: '#EEF1F8',
  },
  gold: {
    300: '#FFE08A',
    400: '#F7C948',
    500: '#E0AC1F',
  },
  red: { 300: '#FF9A90' },
  green: { 300: '#7EE2A8' },
} as const;

export const color = {
  bg: {
    canvas: palette.night[950],
    surface: palette.night[900],
    raised: palette.night[800],
    hover: palette.night[700],
  },
  text: {
    primary: palette.night[50],
    secondary: palette.night[200],
    onAccent: palette.night[950],
    danger: palette.red[300],
    success: palette.green[300],
  },
  accent: {
    default: palette.gold[400],
    hover: palette.gold[300],
    pressed: palette.gold[500],
  },
  border: {
    /** Bordure décorative (séparateurs), non soumise au contraste 3:1 */
    subtle: palette.night[700],
    /** Contour d'un champ ou d'un contrôle : contraste 3:1 obligatoire (WCAG 1.4.11) */
    strong: palette.night[400],
  },
  focus: {
    ring: palette.gold[300],
  },
} as const;

export const font = {
  family: {
    body: "system-ui, -apple-system, 'Segoe UI', Roboto, 'Helvetica Neue', Arial, sans-serif",
    heading: "Georgia, 'Times New Roman', serif",
    mono: "ui-monospace, 'Cascadia Code', 'Source Code Pro', Menlo, Consolas, monospace",
  },
  /** En rem, pour respecter le zoom et la taille de police choisie par l'utilisateur */
  size: {
    sm: '0.875rem',
    md: '1rem',
    lg: '1.25rem',
    xl: '1.5rem',
    '2xl': '2rem',
  },
  weight: {
    regular: '400',
    bold: '700',
  },
  lineHeight: {
    tight: '1.2',
    body: '1.5',
  },
} as const;

export const space = {
  0: '0',
  1: '0.25rem',
  2: '0.5rem',
  3: '0.75rem',
  4: '1rem',
  6: '1.5rem',
  8: '2rem',
  12: '3rem',
} as const;

export const radius = {
  sm: '0.25rem',
  md: '0.5rem',
  full: '9999px',
} as const;

export const size = {
  /** Cible tactile minimale : WCAG 2.5.8 exige 24px, on vise 44px pour le confort */
  touchTarget: '2.75rem',
  focusRingWidth: '3px',
} as const;

export const motion = {
  /** Mis à 0 par la feuille globale quand prefers-reduced-motion est actif */
  duration: {
    fast: '120ms',
    normal: '200ms',
  },
} as const;

export const tokens = { color, font, space, radius, size, motion } as const;
