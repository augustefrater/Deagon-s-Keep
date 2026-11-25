// Unique config ESLint pour tout le code TypeScript du monorepo (apps/web, packages/*)
import js from '@eslint/js';
import { defineConfig, globalIgnores } from 'eslint/config';
import prettier from 'eslint-config-prettier/flat';
import jsxA11y from 'eslint-plugin-jsx-a11y';
import reactHooks from 'eslint-plugin-react-hooks';
import reactRefresh from 'eslint-plugin-react-refresh';
import globals from 'globals';
import tseslint from 'typescript-eslint';

export default defineConfig([
    globalIgnores([
        '**/dist/',
        '**/coverage/',
        'apps/server/',
        // en attente de l'ADR mobile
        'apps/mobile/',
        // Client généré depuis OpenAPI
        'packages/api-client/src/generated',
    ]),

    // TypeScript: règles qui utilisent les types (chaque fichier trouve son tsconfig le plus proche)
    {
        files: ['**/*.{ts,tsx}'],
        extends: [
            js.configs.recommended,
            tseslint.configs.recommendedTypeChecked,
            tseslint.configs.stylisticTypeChecked,
        ],
        languageOptions: {
            parserOptins: {
                projectService: true,
                tsconfigRootDir: import.meta.dirname,
            },
        },
    },

    // React (web): hooks, rechargement à chaud de Vite, accessibilité (WCAG, bloc 03-A)
    {
        files: ['apps/web/**/*.{ts,tsx}'],
        extends: [
            reactHooks.configs.flat.recommended,
            reactRefresh.configs.vite,
            jsxA11y.flatConfigs.strict,
        ],
        languageOptions: {
            globals: globals.browser,
        },
    },

    // Fichiers JS de configuration (eslint.config.js, commitlint.config.js, vite.config.js...)
    {
        files: ['**/*.{js,mjs,cjs}'],
        extends: [js.configs.recommended],
        languageOptions: {
            globals: globals.node,
        },
    },

    // Toujours en dernier: désactive les règles de mise en forme gérées par Prettier
    prettier,
]);
