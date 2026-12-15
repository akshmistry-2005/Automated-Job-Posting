import { defineConfig } from '@playwright/test';

export default defineConfig({
  testDir: './tests',
  timeout: 60_000,
  retries: 0,
  use: {
    baseURL: process.env.HR_PORTAL_URL ?? 'http://localhost:4300',
    trace: 'on-first-retry',
  },
});
