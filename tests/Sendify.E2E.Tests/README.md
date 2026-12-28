# Web end-to-end tests

Playwright tests live in `src/sendify-web/e2e/`. This folder stays as the documented home for the web end-to-end layer next to the other test projects.

From `src/sendify-web`, run `npm run test:e2e`. The default target is the local stack: PostgreSQL, `Sendify.Api` in Development, and the Vite app. `E2E_BASE_URL` points the same suite at another origin. OTP codes are read from the Development log only.

`.github/workflows/pr.yml` runs the Chromium job `web e2e` on pull requests to `main`.
