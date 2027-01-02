import { readFileSync } from 'node:fs';
import { expect, test } from './fixtures';

const email = [
    'From: Jan Testovaci <jan@example.com>',
    'To: urad@example.com',
    'Subject: Testovaci zprava',
    'Date: Mon, 04 Jan 2027 10:00:00 +0100',
    'Content-Type: text/plain; charset=utf-8',
    '',
    'Text testovaci zpravy.',
].join('\r\n');

// The readers of both are assemblies the published app downloads only now.
test('an e-mail and a workbook open in the preview', async ({ page }) => {
    await page.goto('/cases/new');
    await page.getByRole('textbox', { name: /Název spisu/ }).fill('Spis náhledů');
    await page.getByRole('button', { name: 'Založit spis' }).click();
    await page.getByRole('link', { name: 'Nový úkon' }).first().click();
    await page.getByLabel('Soubory úkonu').setInputFiles([
        { name: 'zprava.eml', mimeType: 'message/rfc822', buffer: Buffer.from(email) },
        {
            name: 'sesit.xls',
            mimeType: 'application/vnd.ms-excel',
            buffer: readFileSync(
                new URL('../../../Tests/EvilCase.Tests/Formats/Workbooks/workbook.xls', import.meta.url),
            ),
        },
    ]);
    await expect(page.getByRole('textbox', { name: /Název úkonu/ })).toHaveValue('zprava');
    await page.getByRole('button', { name: 'Založit úkon' }).click();

    await page.getByRole('button', { name: 'sesit.xls', exact: true }).click();
    await expect(page.getByRole('dialog', { name: 'sesit.xls' }).getByRole('table')).toBeVisible();
    await page.keyboard.press('Escape');

    await page.getByRole('button', { name: 'zprava.eml', exact: true }).click();
    await expect(page.getByRole('dialog', { name: 'zprava.eml' }).getByText('Text testovaci zpravy.')).toBeVisible();
});
