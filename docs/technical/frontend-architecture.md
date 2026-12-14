# Architecture du front-end web

Ce document fixe les choix que l'ADR-003 laissait ouverts (« routage, état, formulaires et
composants à fixer dès la première itération ») et décrit comment les pièces s'assemblent.
Il complète les ADR-003 (React + Vite), ADR-004 (PixiJS) et ADR-005 (SignalR).

## Choix retenus

| Besoin                 | Choix                                         | Pourquoi                                                                               |
| ---------------------- | --------------------------------------------- | -------------------------------------------------------------------------------------- |
| Routage                | React Router 8, mode données                  | Standard, routes chargées à la demande (`lazy`), `handle` pour le titre de chaque page |
| Données serveur (REST) | TanStack Query                                | Cache, rechargement, états de chargement et d'erreur sans code à écrire (ADR-003)      |
| État temps réel        | Zustand, un store par session ouverte         | Alimenté par les messages SignalR, lisible hors de React (canvas PixiJS)               |
| Composants accessibles | React Aria Components                         | Clavier, focus, ARIA et tactile gérés par la bibliothèque ; aucun style imposé         |
| Formulaires            | React Aria (`Form`, `TextField`, `validate`)  | Erreurs reliées aux champs et annoncées ; une bibliothèque dédiée seulement si besoin  |
| Carte                  | PixiJS 8 + `@pixi/react` 8                    | ADR-004 ; chargée à la demande, hors du bundle principal                               |
| Styles                 | CSS global + variables `--dk-*`               | Jetons de `@dragons-keep/design-tokens`, partagés avec le mobile                       |
| Tests                  | Vitest, Testing Library, axe-core, Playwright | ADR-003 ; tout le projet en une commande : `npm run test:all`                          |

## Paquets

```text
packages/design-tokens   couleurs, typographie, espacements (TypeScript, sans DOM)
packages/api-client      client REST, contrat SignalR, synchronisation (sans DOM)
apps/web                 l'application React
```

Les deux paquets n'utilisent ni `window` ni `document` : l'application mobile pourra les
réutiliser (ADR-003, « isoler ce code dans un paquet sans dépendance au DOM »). Ils sont
consommés directement en TypeScript par Vite, sans étape de build.

## Synchronisation des vues (ADR-005)

```text
GameHub (serveur)  ──JoinSession(campagne, audience)──▶  instantané de SA projection
        │
        ├── groupe MJ      ──▶ messages complets   ──▶ vue MJ        (/campagnes/:id/mj)
        └── groupe joueurs ──▶ projection filtrée  ──▶ vue joueurs   (/campagnes/:id/table)
```

- `createSessionSync` (`packages/api-client`) rejoint la session, met en attente les messages
  reçus pendant `JoinSession`, ignore ceux dont le numéro de séquence est déjà couvert par
  l'instantané, et rappelle `JoinSession` après chaque reconnexion (les groupes SignalR sont
  perdus à la reconnexion).
- `useGameSession(campaignId, audience)` (`apps/web/src/features/session`) relie cette
  synchronisation à un store Zustand et renvoie l'état à la page.
- La reconnexion avec état (`withStatefulReconnect`) reste désactivée (CVE-2026-56170).

### La vue joueurs ne reçoit jamais d'information cachée

Le front **ne filtre rien** : il affiche ce que le serveur envoie. La garantie vient du serveur
(projection par audience). Côté front, deux protections évitent les erreurs :

1. Les types sont séparés : `PlayersSnapshot` ne contient que des `TokenView`, sans champ
   réservé au MJ. Le store est typé par audience, donc la page joueurs ne peut pas lire
   `hiddenFromPlayers` : le compilateur refuse.
2. La vue joueurs demande toujours l'audience `Players`, et un test le vérifie
   (`app.test.tsx`).

Le contrat des messages (`packages/api-client/src/realtime/contract.ts`) est écrit à la main :
il doit rester aligné avec `IGameClient.cs`. Le chemin du hub est `/hubs/game`
(`apps/web/src/app/config.ts`).

## Carte (ADR-004)

- `features/map/grid.ts` : conversions case ↔ pixels (grille carrée et hexagonale), distance,
  nom des cases (« B3 »). Module pur, testé sans rendu.
- `MapCanvas.tsx` : scène PixiJS, simple projection des props. Chargée avec `React.lazy`.
- `MapTextView.tsx` : vue textuelle alternative, générée depuis le même état. Le canvas est
  opaque aux lecteurs d'écran ; cette liste doit donc toujours être complète.

## Accessibilité (WCAG 2.2 AA)

Ce qui est en place dès le squelette :

- `lang="fr"`, titre de document par page (`handle.title`), lien d'évitement, repères `header`,
  `nav`, `main`.
- Après chaque navigation, le focus va sur le `h1` de la page (`useRouteFocus`), qui est
  ainsi annoncé par le lecteur d'écran.
- Régions `aria-live` permanentes (`AnnouncerProvider`, `useAnnounce`) pour le journal de
  combat et les jets de dés ; `role="status"` pour l'état de connexion.
- Focus visible sur tous les contrôles, cibles d'au moins 44 px, tailles de police en `rem`,
  animations coupées si `prefers-reduced-motion` (CSS) et hook `usePrefersReducedMotion` pour
  les animations PixiJS.
- Contrastes vérifiés automatiquement sur les jetons (`contrast.test.ts`) et dans un vrai
  navigateur (Playwright + axe).

Vérifications automatiques : `eslint-plugin-jsx-a11y` (strict), axe-core dans les tests de
composants (`expectNoAxeViolations`), axe-core sur les pages entières dans Playwright. Elles ne
remplacent pas l'audit manuel au clavier et au lecteur d'écran (NVDA, VoiceOver), à consigner
dans `docs/accessibility/`.

## Ajouter une page

1. Créer le composant dans `src/pages/`, avec un seul `<PageHeading>`.
2. Ajouter la route dans `src/app/routes.tsx` avec `handle: handle('Titre')`, et son chemin
   dans `src/app/paths.ts`.
3. Écrire un test dans `src/app/app.test.tsx` (ou à côté de la fonctionnalité), avec
   `expectNoAxeViolations`.

## Tests

| Où                             | Quoi                                                        |
| ------------------------------ | ----------------------------------------------------------- |
| `packages/*/src/**/*.test.ts`  | Logique pure : contraste, client HTTP, synchronisation      |
| `apps/web/src/**/*.test.ts(x)` | Composants et pages (jsdom), dont l'audit axe               |
| `apps/web/e2e/*.spec.ts`       | Clavier, focus, audit axe complet (contraste) dans Chromium |

La fausse connexion `FakeConnection` (`@dragons-keep/api-client/testing`) simule le serveur :
messages, coupure, reconnexion. `renderApp(url)` monte l'application complète sur une URL.

## Points ouverts

- Valeurs des jetons à aligner sur la maquette Figma (les noms restent stables).
- Client REST généré depuis l'OpenAPI du serveur dans `packages/api-client/src/generated/`,
  dès que les premiers endpoints existeront.
- Authentification (pages de connexion, garde des routes) quand l'API Identity sera prête.
- Message de révélation d'un pion (sortie du brouillard) à ajouter au contrat temps réel.
