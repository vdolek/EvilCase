import { defineConfig, devices } from '@playwright/test';

const baseURL = process.env.E2E_BASE_URL ?? 'http://127.0.0.1:5180';
const publishDirectory = '../../EvilCase.Host/bin/e2e';

// The user that the started host seeds, into a database with no users yet.
export const credentials = { email: 'e2e@example.com', password: 'e2e-password-123' };

// E2E_START_HOST=1 publishes the host in Release and runs it against PostgreSQL on 127.0.0.1:5432.
const hostServer = {
    command:
        `dotnet publish ../../EvilCase.Host --configuration Release --output ${publishDirectory}` +
        ` && cd ${publishDirectory} && dotnet EvilBrains.EvilCase.Host.dll`,
    url: `${baseURL}/health/ready`,
    timeout: 600_000,
    reuseExistingServer: false,
    stdout: 'ignore' as const,
    env: {
        ASPNETCORE_ENVIRONMENT: 'Production',
        ASPNETCORE_URLS: baseURL,
        EvilBrains__EvilCase__ConnectionString:
            process.env.E2E_CONNECTION_STRING ??
            'Host=127.0.0.1;Port=5432;Database=evilcase_e2e;Username=postgres;Password=postgres',
        EvilBrains__EvilCase__Files__RootPath: 'files',
        EvilBrains__EvilCase__Hosting__HttpsRedirection: 'false',
        EvilBrains__EvilCase__Auth__Jwt__Key: 'e2e-only-signing-key-0123456789abcdefghij',
        EvilBrains__EvilCase__Secrets__EncryptionKey: 'ZTJlLW9ubHktZW5jcnlwdGlvbi1rZXktMDEyMzQ1Njc=',
        EvilBrains__EvilCase__Auth__Seed__Email: credentials.email,
        EvilBrains__EvilCase__Auth__Seed__Password: credentials.password,
    },
};

// The session of the seeded user, signed in once: the host allows five sign-ins a minute.
export const storageState = 'test-results/.auth/session.json';

// A local browser outside Playwright's own download, such as a preinstalled Chromium.
const executablePath = process.env.E2E_CHROMIUM_PATH;

export default defineConfig({
    testDir: 'e2e',
    // Every page load rotates the refresh token, so the tests take the stored session in turn.
    workers: 1,
    forbidOnly: !!process.env.CI,
    retries: process.env.CI ? 1 : 0,
    reporter: process.env.CI ? [['github'], ['html', { open: 'never' }]] : 'list',
    use: {
        baseURL,
        trace: 'on-first-retry',
        ...(executablePath ? { launchOptions: { executablePath } } : {}),
    },
    projects: [
        { name: 'sign-in', testMatch: 'sign-in.setup.ts' },
        {
            name: 'desktop',
            use: { ...devices['Desktop Chrome'], viewport: { width: 1440, height: 900 }, storageState },
            dependencies: ['sign-in'],
        },
        { name: 'mobile', use: { ...devices['Pixel 7'], storageState }, dependencies: ['sign-in'] },
    ],
    ...(process.env.E2E_START_HOST === '1' ? { webServer: hostServer } : {}),
});
