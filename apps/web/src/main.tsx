import { StrictMode } from 'react';
import { createRoot } from 'react-dom/client';

import { App } from './app/App';
import { initPreferences } from './features/preferences/preferences-store';
import './styles/global.css';

const root = document.getElementById('root');
if (!root) throw new Error('Élément #root introuvable dans index.html');

// Réglages d'affichage appliqués avant le premier rendu, pour éviter un flash
initPreferences();

createRoot(root).render(
  <StrictMode>
    <App />
  </StrictMode>,
);
