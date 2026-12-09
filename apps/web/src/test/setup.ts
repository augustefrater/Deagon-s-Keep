import '@testing-library/jest-dom/vitest';
import { cleanup } from '@testing-library/react';
import { afterEach, vi } from 'vitest';

import { resetAuthForTests } from '@/features/auth/auth-store';

afterEach(() => {
  cleanup();
  resetAuthForTests();
  vi.unstubAllGlobals();
});

// jsdom n'implémente pas matchMedia (utilisé par usePrefersReducedMotion et React Aria)
if (!('matchMedia' in window)) {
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
