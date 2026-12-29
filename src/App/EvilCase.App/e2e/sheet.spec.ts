import type { Page } from '@playwright/test';
import { expect, test } from './fixtures';

async function dragDown(page: Page, share: number) {
    const box = await page.getByRole('dialog', { name: 'Stav spisu' }).boundingBox();
    if (!box) throw new Error('the sheet is not open');

    const x = box.x + box.width / 2;
    // The title.
    const y = box.y + 32;
    await page.mouse.move(x, y);
    await page.mouse.down();
    // Slower than a flick, so only the distance decides.
    for (let step = 1; step <= 5; step++) {
        await page.waitForTimeout(100);
        await page.mouse.move(x, y + (box.height * share * step) / 5);
    }
    await page.mouse.up();
}

test('a sheet dragged down past a third of its height closes, let go sooner it stays', async ({ page, isMobile }) => {
    test.skip(!isMobile, 'a sheet exists only below lg');
    await page.goto('/cases');
    const field = page.locator('#cases-status-select');
    await field.click();
    const sheet = page.getByRole('dialog', { name: 'Stav spisu' });
    await expect(sheet).toBeVisible();

    await dragDown(page, 0.15);
    await expect(sheet).toBeVisible();
    await expect(sheet).toHaveCSS('translate', 'none');

    await dragDown(page, 0.45);
    await expect(sheet).toBeHidden();
    await expect(field).toContainText('Otevřené');
});
