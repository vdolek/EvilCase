import js from '@eslint/js';
import prettier from 'eslint-config-prettier/flat';
import { defineConfig, globalIgnores } from 'eslint/config';
import tseslint from 'typescript-eslint';

export default defineConfig(
    globalIgnores(['bin', 'obj', 'wwwroot', 'playwright-report', 'test-results', '**/*.js', '**/*.mjs']),
    {
        linterOptions: { noInlineConfig: true, reportUnusedDisableDirectives: 'error' },
    },
    {
        files: ['**/*.ts'],
        extends: [js.configs.recommended, tseslint.configs.strictTypeChecked, tseslint.configs.stylisticTypeChecked],
        languageOptions: {
            parserOptions: {
                projectService: true,
                tsconfigRootDir: import.meta.dirname,
            },
        },
        rules: {
            '@typescript-eslint/ban-ts-comment': [
                'error',
                { 'ts-expect-error': true, 'ts-ignore': true, 'ts-nocheck': true },
            ],
        },
    },
    prettier,
);
