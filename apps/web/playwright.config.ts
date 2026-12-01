import { defineConfig, devices } from '@playwright/test';

const PORT = 5173;

/**
 * Parcours de bout en bout dans un vrai navigateur : clavier, focus, audit axe complet
 * (contraste compris). Le serveur .NET n'est pas nécessaire : les tests vérifient le
 * comportement du front, y compris quand l'API est injoignable.
 */
export default defineConfig({
  testDir: './e2e',
  fullyParallel: true,
  forbidOnly: !!process.env.CI,
  retries: process.env.CI ? 1 : 0,
  reporter: process.env.CI ? [['github'], ['html', { open: 'never' }]] : 'list',
  use: {
    baseURL: `http://localhost:${PORT}`,
    locale: 'fr-FR',
    colorScheme: 'dark',
    trace: 'retain-on-failure',
  },
  projects: [{ name: 'chromium', use: { ...devices['Desktop Chrome'] } }],
  webServer: {
    command: 'npm run dev',
    url: `http://localhost:${PORT}`,
    reuseExistingServer: !process.env.CI,
    timeout: 60_000,
  },
});
