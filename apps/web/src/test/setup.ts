import '@testing-library/jest-dom/vitest';
import { cleanup } from '@testing-library/react';
import { afterEach, vi } from 'vitest';

import { resetAuthForTests } from '@/features/auth/auth-store';
import { resetPreferencesForTests } from '@/features/preferences/preferences-store';

afterEach(() => {
  cleanup();
  resetAuthForTests();
  resetPreferencesForTests();
  vi.unstubAllGlobals();
});

// jsdom ne fournit pas matchMedia (la propriété existe mais vaut undefined).
// Utilisé par usePrefersReducedMotion, React Aria et le panneau de filtres.
if (typeof window.matchMedia !== 'function') {
  Object.defineProperty(window, 'matchMedia', {
    writable: true,
    value: vi.fn((query: string) => ({
      matches: false,
      media: query,
      onchange: null,
      addEventListener: vi.fn(),
      removeEventListener: vi.fn(),
      addListener: vi.fn(),
      removeListener: vi.fn(),
      dispatchEvent: vi.fn(),
    })),
  });
}
