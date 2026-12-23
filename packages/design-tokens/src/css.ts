import { highContrastColor, tokens } from './tokens.ts';

interface TokenTree {
  readonly [key: string]: string | TokenTree;
}

/** `onAccent` → `on-accent`, `2xl` reste `2xl` */
function kebab(key: string): string {
  return key.replace(/[A-Z]/g, (letter) => `-${letter.toLowerCase()}`);
}

function flatten(tree: TokenTree, prefix: string): [string, string][] {
  return Object.entries(tree).flatMap(([key, value]) => {
    const name = `${prefix}-${kebab(key)}`;
    return typeof value === 'string' ? [[name, value] as [string, string]] : flatten(value, name);
  });
}

/**
 * Transforme les jetons en déclarations de variables CSS.
 * `color.bg.surface` devient `--dk-color-bg-surface`, `color.text.onAccent` devient
 * `--dk-color-text-on-accent` (noms en kebab-case, comme le reste du CSS).
 */
export function toCssVariables(tree: TokenTree = tokens, prefix = '--dk'): Record<string, string> {
  return Object.fromEntries(flatten(tree, prefix));
}

/** Feuille de style `:root { ... }` prête à être injectée dans la page. */
export function toCssStylesheet(selector = ':root'): string {
  const declarations = Object.entries(toCssVariables())
    .map(([name, value]) => `  ${name}: ${value};`)
    .join('\n');
  return `${selector} {\n${declarations}\n}\n`;
}

/**
 * Feuille qui remplace les variables de couleur quand le contraste renforcé est activé
 * (attribut `data-high-contrast` sur `<html>`). Les noms des variables ne changent pas.
 */
export function toHighContrastStylesheet(selector = ':root[data-high-contrast]'): string {
  const declarations = Object.entries(toCssVariables({ color: highContrastColor }))
    .map(([name, value]) => `  ${name}: ${value};`)
    .join('\n');
  return `${selector} {\n${declarations}\n}\n`;
}
