import { toCssVariables } from '@dragons-keep/design-tokens';
import { describe, expect, it } from 'vitest';

import css from './global.css?raw';

describe('global.css', () => {
  it('n’utilise que des variables définies par les jetons de la charte', () => {
    const defined = new Set(Object.keys(toCssVariables()));
    const used = [...css.matchAll(/var\((--dk-[\w-]+)\)/g)].map(([, name]) => name);

    expect(used.length).toBeGreaterThan(0);
    expect(used.filter((name) => !defined.has(name!))).toEqual([]);
  });

  it('n’écrit aucune couleur en dur', () => {
    expect(css.match(/#[0-9a-f]{3,8}\b|rgba?\(/gi)).toBeNull();
  });
});
