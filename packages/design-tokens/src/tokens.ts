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
 * Couleurs relevées sur la maquette Figma (bleu roi, fonds presque noirs, accents jaunes).
 * Nuances `hover`/`pressed` et couleurs d'état ajoutées pour l'interface.
 */

export const palette = {
  /** Fonds et textes neutres (maquette Figma) */
  neutral: {
    1000: '#000000',
    950: '#161616',
    800: '#333333',
    500: '#8C8C8C',
    300: '#D9D9D9',
    200: '#BFBFBF',
    0: '#FFFFFF',
  },
  /** Bleu roi des en-têtes et panneaux (maquette Figma) */
  blue: {
    950: '#000A3D',
    900: '#001763',
    800: '#001F84',
    700: '#0028A8',
  },
  /** Jaune des accents (maquette Figma) */
  yellow: {
    400: '#D5DD00',
    300: '#E4EA4D',
    500: '#B8BF00',
    /** Variante plus lumineuse, pour le contraste renforcé */
    200: '#F2F76B',
  },
  /** Turquoise du logo (maquette Figma), décoratif */
  teal: { 400: '#5BBAB6' },
  red: { 300: '#FF9A90', 200: '#FFC2BC' },
  green: { 300: '#7EE2A8', 200: '#B5F2CE' },
} as const;

export const color = {
  bg: {
    canvas: palette.neutral[950],
    surface: palette.blue[900],
    raised: palette.blue[800],
    hover: palette.blue[700],
    /** Départ du dégradé de l'en-tête (vers `surface`) */
    header: palette.blue[950],
  },
  text: {
    primary: palette.neutral[0],
    secondary: palette.neutral[300],
    onAccent: palette.neutral[950],
    danger: palette.red[300],
    success: palette.green[300],
  },
  accent: {
    default: palette.yellow[400],
    hover: palette.yellow[300],
    pressed: palette.yellow[500],
  },
  border: {
    /** Bordure décorative (séparateurs), non soumise au contraste 3:1 */
    subtle: palette.neutral[800],
    /** Contour d'un champ ou d'un contrôle : contraste 3:1 obligatoire (WCAG 1.4.11) */
    strong: palette.neutral[500],
  },
  focus: {
    ring: palette.yellow[400],
  },
  brand: {
    logo: palette.teal[400],
  },
} as const;

/**
 * Variante « contraste renforcé » des couleurs sémantiques (Paramètres de l'application).
 * Même forme que `color` : seules les valeurs des variables CSS changent. Fonds noirs, texte
 * blanc pur, bordures claires et accents plus lumineux. Objectif testé : 7:1 pour le texte
 * (WCAG 1.4.6, niveau AAA) et 4,5:1 pour les contours.
 */
export const highContrastColor = {
  bg: {
    canvas: palette.neutral[1000],
    surface: palette.neutral[1000],
    raised: palette.blue[950],
    hover: palette.blue[800],
    header: palette.neutral[1000],
  },
  text: {
    primary: palette.neutral[0],
    secondary: palette.neutral[0],
    onAccent: palette.neutral[1000],
    danger: palette.red[200],
    success: palette.green[200],
  },
  accent: {
    default: palette.yellow[200],
    hover: palette.neutral[0],
    pressed: palette.yellow[400],
  },
  border: {
    subtle: palette.neutral[200],
    strong: palette.neutral[0],
  },
  focus: {
    ring: palette.yellow[200],
  },
  brand: {
    logo: palette.teal[400],
  },
} as const satisfies { [Group in keyof typeof color]: Record<keyof (typeof color)[Group], string> };

export const font = {
  family: {
    body: "system-ui, -apple-system, 'Segoe UI', Roboto, 'Helvetica Neue', Arial, sans-serif",
    /**
     * Cinzel (SIL OFL 1.1), auto-hébergée dans apps/web/src/assets/fonts : capitales à
     * empattements proches de la maquette. Réservée aux titres, boutons et navigation.
     */
    heading: "Cinzel, Georgia, 'Times New Roman', serif",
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

export const shadow = {
  /** Ombre portée de l'en-tête et des menus (maquette Figma) */
  raised: '0 0.25rem 0.75rem rgb(0 0 0 / 0.6)',
} as const;

export const motion = {
  /** Mis à 0 par la feuille globale quand prefers-reduced-motion est actif */
  duration: {
    fast: '120ms',
    normal: '200ms',
  },
} as const;

export const tokens = { color, font, space, radius, size, shadow, motion } as const;
