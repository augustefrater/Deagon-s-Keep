/// <reference types="vite/client" />

interface ImportMetaEnv {
  /** Origine de l'API en production. Vide en développement (proxy Vite). */
  readonly VITE_API_BASE_URL?: string;
}

interface ImportMeta {
  readonly env: ImportMetaEnv;
}
