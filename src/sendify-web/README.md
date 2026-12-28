# sendify-web

React, TypeScript, and Vite app for Sendify v1. The screens in the tree are language, theme, the API client, the shell, phone registration, and the Telegram Mini App session bridge. Trip and send-request screens are placeholders.

## Run it against the local API

Use a Dev Container terminal. Node.js 22 is already in the container. The API http profile listens on port 5048. Vite listens on port 5173.

Terminal 1, from the repository root:

```bash
dotnet run --project src/Sendify.Api --launch-profile http
```

Terminal 2:

```bash
cd src/sendify-web
npm ci
npm run dev
```

Open [http://localhost:5173](http://localhost:5173).

`npm run dev` proxies `/api` to `http://localhost:5048`. The browser stays on port 5173, so the request is same-origin. The API CORS list already allows `http://localhost:5173` and `http://localhost:4173`, with credentials, so a direct API call can send the refresh cookie. This app does not change that list. The Vite proxy forwards `/api` and the cookie.

To call the API directly instead of through the proxy, copy `.env.example` to `.env` in this folder and set:

```bash
VITE_API_BASE_URL=http://localhost:5048
```

Leave the variable empty to use the proxy. Use `http://localhost:8080` when the API is the Compose container. Vite reads `src/sendify-web/.env`. It does not read the repository root `.env`. The root `.env.example` names the same variable so it is easy to find.

## Try sign-in

1. Start the API with `ASPNETCORE_ENVIRONMENT=Development`. The http launch profile does that.
2. Open the app and choose **Sign in**.
3. Choose a country. The list is Azerbaijan, Georgia, Kazakhstan, Poland, Russia, Turkey, Turkmenistan, Ukraine, and Uzbekistan. A browser region such as `pl-PL` selects Poland. English with no matching region leaves the country empty. Choose Poland and enter `512 345 678`. The app sends `+48512345678`.
4. In the API log, copy the code from `Development OTP for phone ending {Last4} is {Code}`. The HTTP response does not contain the code.
5. Enter the 6-digit code. The screen shows the last 4 digits of the number and a 5-minute countdown. Resend waits 30 seconds on this screen. The API still allows 3 codes per phone per hour.
6. A correct code opens the placeholder dashboard. The header shows the same last 4 digits. **Sign out** returns to the home page.

The API allows 3 codes per phone per hour. The third wrong code locks that code. A fourth send in the same hour returns 429 `otp.rate_limited`. Outside Development, send returns 503 `otp.delivery_unavailable` until an SMS provider is configured.

Playwright covers the same path, and a sender contacting a matching traveler. That contact test posts a trip and a send request, opens **View matches**, chooses a channel, and reads the real `POST /api/v1/contact-events` response. From this folder, `npx playwright install chromium` and `npm run test:e2e`. The suite starts the API in Development and reads the OTP from the Development log. Set `E2E_BASE_URL` to target another origin, and set `E2E_OTP_LOG_PATH` to that environment's Development log. Details are in [local development](../../docs/guides/local-development.md).

The same phone and code create an account or sign in an existing account. The send response is the same in both cases. There is no separate login route. After **Sign out**, enter the same number and a new code from the API log. A reload calls `POST /api/v1/auth/refresh` with the httpOnly cookie and keeps the session.

## Telegram Mini App

The same screens run inside Telegram. On boot the app reads `window.Telegram?.WebApp`. When that object is a Mini App (`initData` is present, or `platform` is a Telegram client), it calls `ready()` and `expand()`, follows Telegram `colorScheme` while `sendify.theme` is `system`, applies Telegram safe-area and viewport insets, and shows Telegram `BackButton` on every route except `/`. An explicit **Light** or **Dark** choice stays in force. A standalone browser keeps the current shell.

When the Mini App has non-empty `initData` and no session, startup posts that payload to `POST /api/v1/auth/telegram`. A linked Telegram user is signed in. An unlinked user is sent to phone OTP, and a successful verify includes the same `initData` so the API can link the account. A rejected payload shows an error and still allows phone sign-in.

## Scripts

| Command | What it does |
| --- | --- |
| `npm run dev` | Vite on port 5173, with `/api` proxied to port 5048. |
| `npm test` | Vitest. Component tests cover the auth screens. |
| `npm run test:e2e` | Playwright registration and sender contact tests in Chromium. Starts the local API and Vite unless `E2E_BASE_URL` is set. |
| `npm run lint` | oxlint, a check that every English translation key exists in each other locale, then `tokens:check`. |
| `npm run tokens:generate` | Writes `src/styles/tokens.generated.css` from `design/tokens.json`. |
| `npm run tokens:check` | Fails when the generated token CSS is missing or stale. |
| `npm run build` | `tsc -b` and the production bundle. |
| `npm run preview` | Serves the production bundle on port 4173. Set `VITE_API_BASE_URL` for that server. The dev proxy is not used. |

## Language

On the first visit the app uses the first supported language in the browser list. English is the fallback when none match. The language menu shows each language in its own name: English, Azərbaycan, Русский, Українська, ქართული, Türkçe, Oʻzbekcha, Türkmen, Қазақша. The choice is stored in `localStorage` under `sendify.locale` and wins on the next visit. The theme control stores `system`, `light`, or `dark` under `sendify.theme`. Strings live in `public/locales/{en,az,ru,uk,ka,tr,uz,tk,kk}/translation.json`. User-facing text goes through `t()`.

## API client

`src/api/endpoints.ts` calls the `/api/v1` routes. The access token stays in memory. The refresh token stays in the `sendify_refresh_token` httpOnly cookie. The web app does not store that token in Zustand, `localStorage`, or `sessionStorage`, and it does not send `refreshToken` in the JSON body. Verify, Telegram sign-in, refresh, and logout use `credentials: 'include'`. On load, the app calls `POST /api/v1/auth/refresh` with an empty JSON object so the cookie can restore the session. Inside Telegram, a missing session then tries `POST /api/v1/auth/telegram`. A 401 from a signed-in call refreshes once and retries. Logout calls `POST /api/v1/auth/logout`, which clears the cookie, and then drops the in-memory session.

Error codes from `application/problem+json` are mapped to translation keys such as `errors.otp.delivery_unavailable`. The UI does not show the server's sentence.

## Routes

| Path | Who can open it |
| --- | --- |
| `/` | Anyone |
| `/about` | Anyone |
| `/login` | Signed-out people |
| `/login/verify` | Signed-out people, after a code is sent |
| `/dashboard`, `/traveler`, `/sender` | Signed-in people. These three pages are placeholders. |
