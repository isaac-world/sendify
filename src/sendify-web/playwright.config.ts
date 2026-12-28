import { defineConfig, devices } from '@playwright/test'

import { localApiBaseUrl, localWebBaseUrl, usesRemoteBaseUrl, webBaseUrl } from './e2e/helpers/env.ts'

const remote = usesRemoteBaseUrl()
const reuseExistingServer = !process.env.CI

export default defineConfig({
  testDir: './e2e',
  testMatch: '**/*.spec.ts',
  fullyParallel: true,
  forbidOnly: Boolean(process.env.CI),
  retries: 0,
  workers: process.env.CI ? 1 : undefined,
  reporter: process.env.CI ? [['github'], ['html', { open: 'never' }]] : [['list'], ['html', { open: 'never' }]],
  timeout: 30_000,
  expect: {
    timeout: 10_000,
  },
  use: {
    baseURL: webBaseUrl(),
    locale: 'en-US',
    trace: 'retain-on-failure',
    screenshot: 'only-on-failure',
    video: 'off',
  },
  projects: [
    {
      name: 'chromium',
      use: { ...devices['Desktop Chrome'] },
    },
  ],
  webServer: remote
    ? undefined
    : [
        {
          name: 'Sendify.Api',
          command: 'node e2e/scripts/start-api.mjs',
          url: `${localApiBaseUrl}/openapi/v1.json`,
          reuseExistingServer: false,
          timeout: 180_000,
          stdout: 'ignore',
          stderr: 'pipe',
        },
        {
          name: 'sendify-web',
          command: 'npm run dev -- --host 127.0.0.1 --port 5173',
          url: localWebBaseUrl,
          reuseExistingServer,
          timeout: 120_000,
        },
      ],
})
