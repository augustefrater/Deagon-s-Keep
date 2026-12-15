/// <reference types="vitest/config" />
import { fileURLToPath, URL } from 'node:url';

import { toCssStylesheet, toHighContrastStylesheet } from '@dragons-keep/design-tokens';
import react from '@vitejs/plugin-react';
import { defineConfig, loadEnv, type Plugin } from 'vite';

/**
 * Injecte les jetons de la charte en variables CSS dans index.html, au build comme en
 * développement : les styles sont disponibles dès le premier rendu, sans script. La variante
 * « contraste renforcé » s'applique quand `<html>` porte `data-high-contrast` (Paramètres).
 */
function designTokens(): Plugin {
  return {
    name: 'dragons-keep:design-tokens',
    transformIndexHtml: () => [
      {
        tag: 'style',
        attrs: { 'data-design-tokens': '' },
        children: toCssStylesheet() + toHighContrastStylesheet(),
        injectTo: 'head-prepend',
      },
    ],
  };
}

export default defineConfig(({ mode }) => {
  const env = loadEnv(mode, process.cwd(), '');
  // API lancée par `docker compose up` (port 8080). Avec `dotnet run` (profil "http"),
  // mettre DK_API_PROXY_TARGET=http://localhost:5001 dans .env.local.
  const apiTarget = env.DK_API_PROXY_TARGET ?? 'http://localhost:8080';

  return {
    plugins: [react(), designTokens()],
    resolve: {
      alias: { '@': fileURLToPath(new URL('./src', import.meta.url)) },
    },
    server: {
      port: 5173,
      strictPort: true,
      // Même origine que le front en développement : le cookie de session passe sans CORS
      proxy: {
        '/api': { target: apiTarget, changeOrigin: true },
        '/hubs': { target: apiTarget, changeOrigin: true, ws: true },
      },
    },
    test: {
      environment: 'jsdom',
      setupFiles: ['./src/test/setup.ts'],
      css: true,
      include: ['src/**/*.test.{ts,tsx}'],
      coverage: {
        provider: 'v8',
        include: ['src/**/*.{ts,tsx}'],
        exclude: ['src/**/*.test.{ts,tsx}', 'src/test/**', 'src/main.tsx'],
      },
    },
  };
});
