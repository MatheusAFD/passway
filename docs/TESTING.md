# Testing

| Type | Where | Tool |
|---|---|---|
| Domain rules | `tests/domain` | MSTest |
| Reading exams and loading data | `tests/importer` | MSTest |
| API and database | `tests/integration` | MSTest, `WebApplicationFactory`, Testcontainers |
| Front-end units | `apps/web/src/**/*.spec.ts` | Vitest |
| Browser | `e2e/web` | Playwright |

```bash
pnpm test                                 # everything but the browser
pnpm nx test Passway.Integration.Tests       # one project
pnpm test:e2e                             # browser
pnpm test:e2e:ui                          # interactive mode
npx playwright test e2e/web/auth.spec.ts  # one file
npx playwright show-report
```

## C# tests

- Name `Method_Scenario_Result`, `sealed` classes, `TestContext.CancellationToken` in every asynchronous call.
- Each integration test gets its own PostgreSQL database, copied from an already migrated template. Docker must be running.
- `ApiFactory` starts the API in memory with a fake clock (`Clock`), e-mail (`Emails`) and AI (`Tutor`). `CreateSignedInClientAsync` returns a client that is already signed in.
- `PostWithKeyAsync` sends the `Idempotency-Key` that some endpoints require, with a new key unless you pass one.

### Measuring the assistant

`AssistantEvals` asks the real AI 26 questions and checks by code whether it looked up the right data, used the right numbers, remembered earlier conversations, refused what it should and proposed only what was asked. **Every run is charged**, so it is skipped until you ask for it. It uses the key stored in `user-secrets`:

```bash
PASSWAY_RUN_PAID_EVALS=1 dotnet test --project tests/integration/Passway.Integration.Tests.csproj --filter "FullyQualifiedName~AssistantEvals" --output Detailed
```

Run it after changing the instructions, the lookups or the model. The AI's replies vary, so read the one that failed before concluding that it got worse. To check only the setup, at no cost, add `Tutor__Provider=Sample`: the replies are samples and most of them fail.

## Browser tests

No browser test calls the real AI: Playwright starts the API with `Tutor__Provider=Sample`, which wins over the key stored on your machine. In the assistant, the message `Quero folga hoje` (I want today off) makes this sample AI propose a day off for today, a Radar search returns three made-up contests, and comparing an exam notice returns one match of each kind and leaves one item out.

Playwright creates the `passway_e2e` database, loads only the examples and starts the API and the web app. Your local database is not touched. Stop `pnpm dev` first, because the API uses the same port. PostgreSQL and Mailpit must be running (`docker compose up -d`).

`signIn(page)`, in `e2e/web/support/auth.ts`, signs in by reading the link from Mailpit. Use a new e-mail in every test, because the test database is reused.

---

## Writing Tests

### Basic structure

```ts
import { test, expect } from '@playwright/test'

test('invalid email is explained', async ({ page }) => {
  await page.goto('/auth/sign-in')
  await page.getByLabel('E-mail').fill('ana')
  await page.getByRole('button', { name: 'Receber link' }).click()

  await expect(page.getByText('E-mail inválido')).toBeVisible()
})
```

---

## Best Practices

### 1. Use accessible locators

Prefer locators that reflect how the user interacts with the page:

```ts
// ✅ Correct — accessible locators (resilient to UI changes)
page.getByRole('button', { name: 'Salvar' })
page.getByLabel('Email')
page.getByText('Bem-vindo')
page.getByPlaceholder('Digite seu nome')
page.getByTestId('user-avatar')  // when there is no accessible alternative

// ❌ Incorrect — fragile selectors
page.locator('.btn-primary')
page.locator('#submit-btn')
page.locator('div > form > button:nth-child(2)')
```

**Order of preference:**
1. `getByRole()` — buttons, links, headings, inputs
2. `getByLabel()` — form fields
3. `getByText()` — visible text
4. `getByPlaceholder()` — inputs with a placeholder
5. `getByTestId()` — last resort, add `data-testid` to the component

### 2. Use web-first assertions

Playwright assertions retry automatically until the timeout. Never extract values by hand.

```ts
// ✅ Web-first assertions (auto-retry, async)
await expect(page.getByRole('heading')).toHaveText('Dashboard')
await expect(page.getByRole('button')).toBeEnabled()
await expect(page).toHaveURL('/dashboard')
await expect(page.getByText('Carregando')).not.toBeVisible()

// ❌ Manual assertions (no retry, flaky)
const text = await page.textContent('h1')
expect(text).toBe('Dashboard')
```

### 3. Isolate the tests

Each test must be independent. Do not rely on state left by earlier tests.

```ts
// ✅ Each test sets up its own state
test('should display user profile', async ({ page }) => {
  // Setup: navigate and sign in
  const email = await signIn(page)

  // Test: check the profile
  await page.goto('/profile')
  await expect(page.getByText(email)).toBeVisible()
})
```

### 4. Use `test.describe` to group

```ts
test.describe('User Profile', () => {
  test.describe('when authenticated', () => {
    test('should display user info', async ({ page }) => { /* ... */ })
    test('should allow editing name', async ({ page }) => { /* ... */ })
  })

  test.describe('when not authenticated', () => {
    test('should redirect to sign-in', async ({ page }) => { /* ... */ })
  })
})
```

### 5. Avoid `waitForTimeout`

Never use fixed waits. Use locators and assertions that retry automatically.

```ts
// ✅ Smart wait through an assertion
await expect(page.getByRole('table')).toBeVisible()

// ✅ Wait for navigation
await page.waitForURL('/dashboard')

// ❌ Fixed wait (flaky, slow)
await page.waitForTimeout(3000)
```

### 6. Use `beforeEach` for repeated setup

```ts
test.describe('Dashboard', () => {
  test.beforeEach(async ({ page }) => {
    // Sign in before each test
    await signIn(page)
  })

  test('should display stats', async ({ page }) => {
    await expect(page.getByText('Total de Usuários')).toBeVisible()
  })

  test('should display recent activity', async ({ page }) => {
    await expect(page.getByRole('heading', { name: 'Atividade Recente' })).toBeVisible()
  })
})
```

---

## Advanced Patterns

### Intercepting and mocking the API

```ts
test('should display users from API', async ({ page }) => {
  // Intercept the API call
  await page.route('**/api/users', (route) =>
    route.fulfill({
      status: 200,
      contentType: 'application/json',
      body: JSON.stringify([
        { id: '1', name: 'João', email: 'joao@example.com' },
      ]),
    }),
  )

  await page.goto('/users')
  await expect(page.getByText('João')).toBeVisible()
})
```

### Testing navigation and redirects

```ts
test('should redirect unauthenticated user to sign-in', async ({ page }) => {
  await page.goto('/dashboard')
  await expect(page).toHaveURL(/\/auth\/sign-in/)
})
```

### Testing responsiveness

```ts
test('should show mobile menu on small screens', async ({ page }) => {
  await page.setViewportSize({ width: 375, height: 667 })
  await page.goto('/')

  await expect(page.getByRole('button', { name: 'Menu' })).toBeVisible()
  await expect(page.getByRole('navigation')).not.toBeVisible()

  await page.getByRole('button', { name: 'Menu' }).click()
  await expect(page.getByRole('navigation')).toBeVisible()
})
```

---

## Debugging

### UI Mode

The most powerful mode for debugging. It lets you watch the test run, inspect the DOM and time travel between steps.

```bash
pnpm test:e2e:ui
```

### Headed Mode

Watch the browser during the run:

```bash
npx playwright test --headed
```

### Debug Mode

Pause at each step and inspect:

```bash
npx playwright test --debug
```

### Trace Viewer

After a failure, Playwright generates traces automatically (in CI with retries). To open them:

```bash
npx playwright show-report
```

### Adding a pause in the code

```ts
test('debug this', async ({ page }) => {
  await page.goto('/')
  await page.pause()  // Opens the Playwright Inspector
  // ...
})
```

---

## Configuration

The configuration is in `playwright.config.ts` at the root of the monorepo. Main options:

| Option | Value | Description |
|---|---|---|
| `fullyParallel` | `true` | Tests run in parallel |
| `forbidOnly` | `!!process.env.CI` | Fails if `.only` reaches CI |
| `retries` | `2` in CI, `0` locally | Automatic retries |
| `workers` | `1` in CI, auto locally | Number of parallel workers |
| `reporter` | `'html'` | HTML report |

---

## References

- [Playwright — Getting Started](https://playwright.dev/docs/intro)
- [Playwright — Best Practices](https://playwright.dev/docs/best-practices)
- [Playwright — Locators](https://playwright.dev/docs/locators)
- [Playwright — Assertions](https://playwright.dev/docs/test-assertions)
- [Playwright — Web Server](https://playwright.dev/docs/test-webserver)
- [Playwright — Test Configuration](https://playwright.dev/docs/test-configuration)
