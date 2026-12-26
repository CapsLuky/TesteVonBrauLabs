import { defineConfig } from '@playwright/test';
import { loadEnvFile } from 'node:process';

loadEnvFile('../.env');
export default defineConfig({
  testDir: './e2e',
  workers: 1,
  use: {
    baseURL:
      process.env.OFFLINE_ORIGIN ?? 'http://127.0.0.1:' + (process.env.PORTAL_PORT ?? '4200'),
    viewport: { width: 1440, height: 900 },
    locale: 'en-US',
    timezoneId: 'UTC',
  },
});
