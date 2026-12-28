import { credentials, expect, test } from './fixtures';

test.use({ storageState: { cookies: [], origins: [] }, signedOut: true });

test('a page opened signed out signs in, returns to it and signs out', async ({ page }) => {
    await page.goto('/cases');

    await expect(page).toHaveURL(/\/login\?returnUrl=%2Fcases$/);
    await page.getByRole('textbox', { name: 'E-mail' }).fill(credentials.email);
    await page.getByLabel('Heslo', { exact: true }).fill(credentials.password);
    await page.getByRole('button', { name: 'Přihlásit se' }).click();

    await expect(page.getByRole('heading', { level: 1, name: 'Spisy' })).toBeVisible();
    await expect(page).toHaveURL(/\/cases$/);

    await page.getByRole('button', { name: /Uživatelské menu/ }).click();
    await page.getByRole('menuitem', { name: 'Odhlásit' }).click();
    await expect(page.getByRole('heading', { name: 'Přihlášení' })).toBeVisible();

    await page.goto('/cases');
    await expect(page).toHaveURL(/\/login\?returnUrl=%2Fcases$/);
});
