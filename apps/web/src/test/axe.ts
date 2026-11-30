import axe, { type Result } from 'axe-core';
import { expect } from 'vitest';

function describeViolations(violations: Result[]): string {
  return violations
    .map((v) => `- [${v.id}] ${v.help}\n  ${v.nodes.map((n) => n.html).join('\n  ')}`)
    .join('\n');
}

/**
 * Vérifie un fragment rendu avec axe-core (règles WCAG 2.0 à 2.2, niveaux A et AA).
 *
 * jsdom ne calcule ni mise en page ni couleurs : le contraste est contrôlé par les tests des
 * jetons (packages/design-tokens) et par Playwright dans un vrai navigateur (e2e/).
 */
export async function expectNoAxeViolations(container: Element) {
  const results = await axe.run(container, {
    runOnly: {
      type: 'tag',
      values: ['wcag2a', 'wcag2aa', 'wcag21a', 'wcag21aa', 'wcag22aa', 'best-practice'],
    },
    rules: {
      'color-contrast': { enabled: false },
      // Un fragment isolé n'a pas forcément de <main> ni de <h1> : vérifié en e2e sur la page entière
      region: { enabled: false },
      'page-has-heading-one': { enabled: false },
      'landmark-one-main': { enabled: false },
    },
  });
  expect(results.violations, describeViolations(results.violations)).toEqual([]);
}
