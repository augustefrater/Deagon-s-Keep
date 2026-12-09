import AxeBuilder from '@axe-core/playwright';
import { expect, test, type Page } from '@playwright/test';

const WCAG_TAGS = ['wcag2a', 'wcag2aa', 'wcag21a', 'wcag21aa', 'wcag22aa'];

async function expectNoAxeViolations(page: Page) {
  const results = await new AxeBuilder({ page }).withTags(WCAG_TAGS).analyze();
  const summary = results.violations.flatMap((v) =>
    v.nodes.map((node) => `${v.id}: ${node.target.join(' ')} (${node.failureSummary ?? ''})`),
  );
  expect(summary).toEqual([]);
}

test.describe('accueil', () => {
  test('respecte WCAG 2.2 AA selon axe, contraste compris', async ({ page }) => {
    await page.goto('/');
    await expect(page.getByRole('heading', { level: 1 })).toHaveText('Bienvenue à la table');
    await expectNoAxeViolations(page);
  });

  test('le lien d’évitement est le premier arrêt du clavier et mène au contenu', async ({
    page,
  }) => {
    await page.goto('/');
    await expect(page.getByRole('heading', { level: 1 })).toBeVisible();
    await page.keyboard.press('Tab');
    const skipLink = page.getByRole('link', { name: 'Aller au contenu' });
    await expect(skipLink).toBeFocused();
    await expect(skipLink).toBeInViewport();

    await page.keyboard.press('Enter');
    await expect(page.locator('main')).toBeFocused();
  });

  test('ouvre la vue MJ au clavier seul', async ({ page }) => {
    await page.goto('/');
    await page.getByRole('textbox', { name: /Identifiant de la campagne/ }).focus();
    await page.keyboard.type('demo');
    await page.keyboard.press('Enter');

    await expect(page).toHaveURL(/\/campagnes\/demo\/mj$/);
    await expect(page.getByRole('heading', { level: 1, name: 'Vue MJ' })).toBeFocused();
    await expect(page).toHaveTitle("Vue MJ · Dragon's Keep");
  });
});

test.describe('vue joueurs', () => {
  test('signale une session injoignable sans planter', async ({ page }) => {
    await page.goto('/campagnes/demo/table');
    // Aucun serveur .NET pendant ce test : la connexion échoue et l'état l'indique
    await expect(page.getByRole('status')).toContainText('Déconnecté', { timeout: 15_000 });
    await expect(page.getByRole('region', { name: 'Pions sur la carte' })).toBeVisible();
    await expectNoAxeViolations(page);
  });
});

test.describe('connexion et inscription', () => {
  for (const [path, title] of [
    ['/connexion', 'Connexion'],
    ['/inscription', 'Inscription'],
  ] as const) {
    test(`${title} respecte WCAG 2.2 AA, erreurs affichées comprises`, async ({ page }) => {
      await page.goto(path);
      await expect(page.getByRole('heading', { level: 1 })).toHaveText(title);
      await expectNoAxeViolations(page);

      // Envoi du formulaire vide : les messages d'erreur doivent eux aussi être lisibles
      await page.getByRole('button', { name: /Se connecter|Créer mon compte/ }).click();
      await expect(page.locator('[aria-invalid="true"]').first()).toBeVisible();
      await expectNoAxeViolations(page);
    });
  }

  test('la page reste utilisable à 320px de large sans défilement horizontal', async ({ page }) => {
    await page.setViewportSize({ width: 320, height: 640 });
    await page.goto('/inscription');
    await expect(page.getByRole('heading', { level: 1 })).toBeVisible();
    const overflow = await page.evaluate(
      () => document.documentElement.scrollWidth > document.documentElement.clientWidth,
    );
    expect(overflow).toBe(false);
  });
});

/** Simule un joueur connecté : jeton conservé et réponses de l'API d'authentification. */
async function signIn(page: Page) {
  await page.route('**/api/auth/refresh', (route) =>
    route.fulfill({
      json: { tokenType: 'Bearer', accessToken: 'a', expiresIn: 900, refreshToken: 'r2' },
    }),
  );
  await page.route('**/api/account', (route) =>
    route.fulfill({ json: { id: 'u1', email: 'ysolde@exemple.fr', displayName: 'Ysolde' } }),
  );
  await page.addInitScript(() => sessionStorage.setItem('dk.refreshToken', 'r1'));
}

test.describe('mes campagnes', () => {
  test('respecte WCAG 2.2 AA, menu du compte et liste déroulante ouverts compris', async ({
    page,
  }) => {
    await signIn(page);
    await page.goto('/campagnes');
    await expect(page.getByRole('heading', { level: 1 })).toHaveText('Mes campagnes');
    await expectNoAxeViolations(page);

    await page.getByRole('button', { name: 'Compte de Ysolde' }).click();
    await expect(page.getByRole('menu')).toBeVisible();
    await expectNoAxeViolations(page);
    await page.keyboard.press('Escape');

    await page.getByRole('button', { name: /Trier par/ }).click();
    await expect(page.getByRole('listbox')).toBeVisible();
    await expectNoAxeViolations(page);
  });

  test('reste lisible à 320px de large sans défilement horizontal', async ({ page }) => {
    await signIn(page);
    await page.setViewportSize({ width: 320, height: 640 });
    await page.goto('/campagnes');
    await expect(page.getByRole('heading', { level: 1 })).toBeVisible();
    const overflow = await page.evaluate(
      () => document.documentElement.scrollWidth > document.documentElement.clientWidth,
    );
    expect(overflow).toBe(false);
  });
});

test.describe('vue MJ', () => {
  test('respecte WCAG 2.2 AA sur chaque onglet du panneau de la table', async ({ page }) => {
    await page.goto('/campagnes/demo/mj');
    await expect(page.getByRole('heading', { level: 1 })).toHaveText('Vue MJ');
    for (const name of ['Journal', 'Pions', 'Actions']) {
      await page.getByRole('tab', { name }).click();
      await expect(page.getByRole('tab', { name })).toHaveAttribute('aria-selected', 'true');
      await expectNoAxeViolations(page);
    }
  });
});

test.describe('tableau de bord MJ', () => {
  for (const path of ['', '/cartes', '/joueurs', '/pnj', '/musique']) {
    test(`/campagnes/demo${path} respecte WCAG 2.2 AA`, async ({ page }) => {
      await signIn(page);
      await page.goto(`/campagnes/demo${path}`);
      await expect(page.getByRole('heading', { level: 1 })).toBeVisible();
      await expectNoAxeViolations(page);
    });
  }
});
