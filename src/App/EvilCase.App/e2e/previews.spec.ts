import { readFileSync } from 'node:fs';
import { expect, test } from './fixtures';
import { onePagePdf } from './pdf';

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

test('the text of a PDF is written, edited and returned to an older version', async ({ page, isMobile }) => {
    await page.goto('/cases/new');
    await page.getByRole('textbox', { name: /Název spisu/ }).fill('Spis přepisů');
    await page.getByRole('button', { name: 'Založit spis' }).click();
    await page.getByRole('link', { name: 'Nový úkon' }).first().click();
    await page
        .getByLabel('Soubory úkonu')
        .setInputFiles({ name: 'vyzva.pdf', mimeType: 'application/pdf', buffer: onePagePdf('Vyzva') });
    await expect(page.getByRole('textbox', { name: /Název úkonu/ })).toHaveValue('vyzva');
    await page.getByRole('button', { name: 'Založit úkon' }).click();

    await page.getByRole('button', { name: 'vyzva.pdf', exact: true }).click();
    const preview = page.getByRole('dialog', { name: 'vyzva.pdf' });
    const text = preview.getByRole('textbox', { name: /Obsah souboru/ });
    const shown = preview.locator('.ProseMirror');
    const more = preview.getByRole('button', { name: 'Další akce se souborem' }).filter({ visible: true });
    await preview.getByRole('button', { name: 'Text', exact: true }).click();

    await preview.getByRole('button', { name: 'Napsat text' }).click();
    await text.click();
    // Deleting everything leaves the separator of the page; the note in brackets is stored as written.
    await page.keyboard.press('ControlOrMeta+a');
    await page.keyboard.press('Backspace');
    await page.keyboard.type('Částka [nečitelné] Kč');
    // A quote over the page leaves its separator outside.
    await page.keyboard.press('ControlOrMeta+a');
    await preview.getByRole('button', { name: 'Citace' }).click();
    await preview.getByRole('button', { name: 'Uložit' }).click();
    await expect(preview.getByText('V přepisu je 1 nečitelné místo.')).toBeVisible();
    await expect(preview.locator('[data-page="Strana 1"]')).toBeVisible();

    await more.click();
    await page.getByRole('menuitem', { name: 'Upravit' }).click();
    await text.click();
    await page.keyboard.press('ControlOrMeta+a');
    await page.keyboard.type('Druhá verze');
    await preview.getByRole('button', { name: 'Uložit' }).click();
    await expect(shown).toContainText('Druhá verze');

    if (isMobile) {
        await more.click();
        await page.getByRole('menuitem', { name: 'Verze (2)' }).click();
    } else {
        await preview.getByRole('button', { name: 'Verze přepisu, 2' }).click();
    }
    await preview
        .getByRole('group', { name: 'Verze přepisu' })
        .getByRole('button', { name: /Verze 2 z 2/ })
        .click();
    await page.getByRole('button', { name: /^Verze 1/ }).click();
    await expect(shown).toContainText('Částka [nečitelné] Kč');
    await preview.getByRole('button', { name: /^Vrátit/ }).click();
    await page
        .getByRole('dialog', { name: 'Vrátit se k verzi' })
        .getByRole('button', { name: 'Vrátit', exact: true })
        .click();
    await expect(preview.getByText('Starší verze přepisu')).toBeHidden();
    await expect(shown).toContainText('Částka [nečitelné] Kč');
});
