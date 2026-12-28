import { test as base, expect } from '@playwright/test';
import { credentials, storageState as sessionFile } from '../playwright.config';

export { credentials, expect };

// Chromium reports every 401 response as a failed resource; a signed-out visit expects them.
const unauthorized = 'the server responded with a status of 401';

interface Fixtures {
    signedOut: boolean;
    // Console errors a test provokes itself.
    expectedErrors: RegExp | null;
    consoleErrors: undefined;
    keptSession: undefined;
}

export const test = base.extend<Fixtures>({
    signedOut: [false, { option: true }],
    expectedErrors: [null, { option: true }],

    consoleErrors: [
        async ({ page, signedOut, expectedErrors }, use) => {
            const errors: string[] = [];
            page.on('console', (message) => {
                if (message.type() === 'error' && !(signedOut && message.text().includes(unauthorized)))
                    errors.push(message.text());
            });
            page.on('pageerror', (error) => errors.push(error.message));

            await use(undefined);

            const unexpected = errors.filter((error) => !expectedErrors?.test(error));
            expect(unexpected, 'the browser console has no errors, CSP violations included').toEqual([]);
        },
        { auto: true },
    ],

    // The refresh token of the stored session is spent by use, so each test hands its replacement on. A test cut
    // short may hand on a spent one; the next one then signs in again.
    keptSession: [
        async ({ context, storageState }, use) => {
            const kept = storageState === sessionFile;
            if (kept && !(await context.request.post('/api/auth/refresh')).ok()) {
                const response = await context.request.post('/api/auth/login', { data: credentials });
                expect(response.status(), 'the seeded user signs in').toBe(200);
            }

            await use(undefined);

            if (kept) await context.storageState({ path: sessionFile });
        },
        { auto: true },
    ],
});
