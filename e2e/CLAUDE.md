# CLAUDE.md — E2E Tests (Playwright)

> Full rules and best practices in [`docs/TESTING.md`](../docs/TESTING.md).

- Tests live in `e2e/web/{feature}.spec.ts` (baseURL `http://localhost:3000`).
- Sign in with `signIn(page)` from `support/auth.ts`. It reads the login link from Mailpit.
- Use a new e-mail in every test (`uniqueEmail()`): the local database is reused.
- Use accessible locators (`getByRole`, `getByLabel`, `getByText`) and web-first assertions (`await expect(locator).toHaveText(...)`). Never CSS selectors or fixed waits.

```bash
docker compose up -d          # PostgreSQL and Mailpit must be running
pnpm test:e2e                 # starts web and API by itself
pnpm test:e2e:ui              # interactive mode
npx playwright test e2e/web/auth.spec.ts
npx playwright show-report
```
