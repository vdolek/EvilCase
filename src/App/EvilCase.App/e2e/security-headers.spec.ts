import { expect, test } from './fixtures';

test.use({ storageState: { cookies: [], origins: [] }, signedOut: true });

// The headers themselves are tested on the test server; only the published app shows that it runs under them.
test('the published app starts under its content security policy', async ({ page }) => {
    const response = await page.goto('/login');

    expect(response?.headers()['content-security-policy']).toContain("script-src 'self' 'wasm-unsafe-eval'");
    await expect(page.getByRole('heading', { name: 'Přihlášení' })).toBeVisible();
});
