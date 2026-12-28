import { expect, test } from './fixtures';
import { onePagePdf } from './pdf';

test('a new case takes a new act with a PDF, whose preview opens', async ({ page }) => {
    await page.goto('/cases/new');
    await page.getByRole('textbox', { name: /Název spisu/ }).fill('Testovací spis');
    await page.getByRole('button', { name: 'Založit spis' }).click();
    await expect(page.getByRole('heading', { level: 1, name: 'Testovací spis' })).toBeVisible();

    await page.getByRole('link', { name: 'Nový úkon' }).first().click();
    await page.getByLabel('Soubory úkonu').setInputFiles({
        name: 'listina.pdf',
        mimeType: 'application/pdf',
        buffer: onePagePdf('Testovaci listina'),
    });
    // After the file, which names the act until the user does.
    await expect(page.getByRole('textbox', { name: /Název úkonu/ })).toHaveValue('listina');
    await page.getByRole('textbox', { name: /Název úkonu/ }).fill('Testovací úkon');
    await page.getByRole('button', { name: 'Založit úkon' }).click();
    await expect(page.getByRole('heading', { level: 1, name: 'Testovací úkon' })).toBeVisible();

    await page.getByRole('button', { name: 'listina.pdf', exact: true }).click();
    const preview = page.getByRole('dialog', { name: 'listina.pdf' });
    await expect(preview.getByRole('document').getByText('Testovaci listina')).toBeVisible();
});
