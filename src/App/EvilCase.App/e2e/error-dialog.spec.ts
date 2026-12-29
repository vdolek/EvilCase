import { expect, test } from './fixtures';

const trace = '4bf92f3577b34da6a3ce929d0e0e4736';

test.use({
    expectedErrors:
        /status of 50[02]|a second error|API request failed|Unhandled exception rendering component|JsonException|error dialog got no version|ERR_FAILED|dynamically imported module/,
});

test('a server error opens the dialog with the trace id, and a further error leaves it alone', async ({ page }) => {
    await page.route('**/api/cases**', (route) =>
        route.fulfill({
            status: 500,
            contentType: 'application/problem+json',
            body: JSON.stringify({ title: 'Error', status: 500, traceId: `00-${trace}-00f067aa0ba902b7-01` }),
        }),
    );

    await page.goto('/cases');

    const dialog = page.getByRole('dialog', { name: 'Něco se pokazilo' });
    await expect(dialog).toContainText('Server neočekávaně selhal');

    await expect(page.locator('html')).toHaveClass(/ec-scroll-locked/);
    await dialog.getByRole('button', { name: 'Podrobnosti' }).click();
    await expect(dialog).toContainText(trace);
    await expect(dialog).toContainText('500 Internal Server Error');

    await page.evaluate(() => {
        setTimeout(() => {
            throw new Error('a second error');
        });
    });
    await dialog.getByRole('button', { name: 'Zavřít' }).last().click();

    await expect(dialog).toHaveCount(0);
    await expect(page.locator('html')).not.toHaveClass(/ec-scroll-locked/);
});

test('a 502 of the API stays on the page, a 502 of a proxy opens the dialog', async ({ page }) => {
    let contentType = 'application/problem+json';
    await page.route('**/api/ai/settings', (route) => route.fulfill({ status: 502, contentType, body: '{}' }));

    await page.goto('/settings/ai-assistant');
    await expect(page.getByRole('alert').filter({ hasText: 'Nastavení se nepodařilo načíst' })).toBeVisible();

    const dialog = page.getByRole('dialog', { name: 'Něco se pokazilo' });
    await expect(dialog).toHaveCount(0);

    contentType = 'text/html';
    await page.getByRole('button', { name: 'Zkusit znovu' }).first().click();

    await expect(dialog).toContainText('Server neočekávaně selhal');
});

test('an exception no component handles opens the dialog with its stack', async ({ page }) => {
    await page.route('**/api/cases**', (route) => route.fulfill({ contentType: 'application/json', body: 'not json' }));

    await page.goto('/cases');

    const dialog = page.getByRole('dialog', { name: 'Něco se pokazilo' });
    await expect(dialog).toContainText('Aplikace narazila na chybu');

    await dialog.getByRole('button', { name: 'Podrobnosti' }).click();
    await expect(dialog).toContainText('JsonException');
});

test('the app starts when the dialog script cannot be loaded', async ({ page }) => {
    await page.route('**/js/error-dialog.js', (route) => route.abort());

    await page.goto('/cases');

    await expect(page.getByRole('heading', { level: 1, name: 'Spisy' })).toBeVisible();
});
