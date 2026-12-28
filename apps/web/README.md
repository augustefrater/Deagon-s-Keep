# Dragon's Keep : application web

SPA React 19 + TypeScript construite avec Vite (ADR-003). La carte est rendue avec PixiJS 8
(ADR-004) et les vues se synchronisent en direct via SignalR (ADR-005).

L'architecture et les choix sont expliqués dans
[docs/technical/frontend-architecture.md](../../docs/technical/frontend-architecture.md).

## Démarrer

Prérequis : Node.js 24 (voir `.nvmrc`).

```sh
# À la racine du dépôt : installe toutes les dépendances (web et paquets partagés)
npm install

# Lance le front sur http://localhost:5173
npm run dev
```

Le front fonctionne sans le serveur .NET : les pages s'affichent et l'état de connexion indique
« Déconnecté ». Pour la connexion et la synchronisation en direct, lancez aussi l'API avec
`docker compose up` à la racine (port 8080). Vite relaie `/api` et `/hubs` vers ce serveur. Si
vous lancez l'API avec `dotnet run` (port 5001), copiez `.env.example` en `.env.local` et mettez
`DK_API_PROXY_TARGET=http://localhost:5001`.

## Commandes

| Commande (à la racine)              | Effet                                                    |
| ----------------------------------- | -------------------------------------------------------- |
| `npm run dev`                       | Serveur de développement avec rechargement à chaud       |
| `npm test`                          | Tous les tests unitaires et de composants (Vitest)       |
| `npm run test:e2e`                  | Parcours clavier et audit axe dans Chromium (Playwright) |
| `npm run test:server`               | Tests du serveur .NET (`dotnet test`, Docker démarré)    |
| `npm run test:all`                  | Tous les tests : unitaires, e2e, puis serveur            |
| `npm run lint`                      | ESLint, dont les règles d'accessibilité `jsx-a11y`       |
| `npm run typecheck`                 | Vérification des types de tous les paquets               |
| `npm run build -w apps/web`         | Build de production dans `apps/web/dist`                 |
| `npm run test:coverage -w apps/web` | Couverture des tests du front                            |

Avant le premier `npm run test:e2e`, installez le navigateur de test une fois :
`npx playwright install chromium` (depuis `apps/web`).

## Arborescence

```text
src/
  app/        démarrage : fournisseurs, routes, mises en page, configuration
  pages/      un composant par route, mince : il assemble des fonctionnalités
  features/   fonctionnalités métier (session temps réel, carte...), avec leurs tests
  shared/     briques sans métier : composants d'interface, accessibilité, client API
  styles/     feuille globale ; les couleurs viennent des jetons de la charte
  test/       configuration et utilitaires de test
e2e/          tests Playwright
```

Sens des dépendances : `app → pages → features → shared`. Une fonctionnalité n'importe pas
une autre fonctionnalité ; ce qui est commun descend dans `shared/` ou dans un paquet.

## Visuels

Images dans `src/assets/art` (peintures) et `src/assets/maps` (cartes vues de dessus, au rapport
largeur/hauteur de leur grille), icônes dans `src/shared/ui/icon-paths.ts`. N'ajoutez que des
visuels libres de droits, et déclarez-les dans `src/features/credits/credits.ts` : la page
`/credits` affiche les sources et les licences.

## Paquets partagés

- `@dragons-keep/api-client` (`packages/api-client`) : client REST, contrat et synchronisation
  SignalR, sans dépendance au DOM, réutilisable par le mobile.
- `@dragons-keep/design-tokens` (`packages/design-tokens`) : couleurs, typographie,
  espacements ; injectés en variables CSS `--dk-*` dans `index.html` au build.
