# Testing

| Tipo | Onde | Ferramenta |
|---|---|---|
| Regras de domínio | `tests/domain` | MSTest |
| Leitura de provas e carga | `tests/importer` | MSTest |
| API e banco | `tests/integration` | MSTest, `WebApplicationFactory`, Testcontainers |
| Unidades do front | `apps/web/src/**/*.spec.ts` | Vitest |
| Navegador | `e2e/web` | Playwright |

```bash
pnpm test                                 # tudo menos navegador
pnpm nx test Passway.Integration.Tests       # um projeto
pnpm test:e2e                             # navegador
pnpm test:e2e:ui                          # modo interativo
npx playwright test e2e/web/auth.spec.ts  # um arquivo
npx playwright show-report
```

## Testes em C#

- Nome `Metodo_Cenario_Resultado`, classes `sealed`, `TestContext.CancellationToken` em toda chamada assíncrona.
- Cada teste de integração recebe um banco PostgreSQL próprio, copiado de um modelo já migrado. Precisa do Docker ligado.
- `ApiFactory` sobe a API em memória com relógio (`Clock`), e-mail (`Emails`) e IA (`Tutor`) falsos. `CreateSignedInClientAsync` devolve um cliente já logado.

### Medição do assistente

`AssistantEvals` faz 26 perguntas à IA de verdade e confere por código se ela consultou o dado certo, usou os números certos, lembrou de conversas anteriores, recusou o que devia e propôs só o que foi pedido. **Cada execução é cobrada**, então ela fica pulada até você pedir. Usa a chave guardada em `user-secrets`:

```bash
PASSWAY_RUN_PAID_EVALS=1 dotnet test --project tests/integration/Passway.Integration.Tests.csproj --filter "FullyQualifiedName~AssistantEvals" --output Detailed
```

Rode depois de mudar a instrução, as consultas ou o modelo. As respostas da IA variam, então leia a que falhou antes de concluir que piorou. Para conferir só a montagem, sem custo, acrescente `Tutor__Provider=Sample`: as respostas são de exemplo e a maioria falha.

## Testes no navegador

Nenhum teste do navegador chama a IA de verdade: o Playwright liga a API com `Tutor__Provider=Sample`, que vale mais que a chave guardada na sua máquina. No assistente, a mensagem `Quero folga hoje` faz essa IA de exemplo propor uma folga para hoje.

O Playwright cria o banco `passway_e2e`, carrega só os exemplos e sobe a API e a web. Seu banco local não é tocado. Pare o `pnpm dev` antes, porque a API usa a mesma porta. PostgreSQL e Mailpit precisam estar ligados (`docker compose up -d`).

`signIn(page)`, em `e2e/web/support/auth.ts`, faz o login lendo o link no Mailpit. Use um e-mail novo por teste, porque o banco dos testes é reaproveitado.

---

## Escrevendo Testes

### Estrutura básica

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

## Boas Práticas

### 1. Use locators acessíveis

Prefira locators que refletem como o usuário interage com a página:

```ts
// ✅ Correto — locators acessíveis (resistentes a mudanças de UI)
page.getByRole('button', { name: 'Salvar' })
page.getByLabel('Email')
page.getByText('Bem-vindo')
page.getByPlaceholder('Digite seu nome')
page.getByTestId('user-avatar')  // quando não há alternativa acessível

// ❌ Incorreto — seletores frágeis
page.locator('.btn-primary')
page.locator('#submit-btn')
page.locator('div > form > button:nth-child(2)')
```

**Ordem de preferência:**
1. `getByRole()` — botões, links, headings, inputs
2. `getByLabel()` — campos de formulário
3. `getByText()` — texto visível
4. `getByPlaceholder()` — inputs com placeholder
5. `getByTestId()` — último recurso, adicionar `data-testid` no componente

### 2. Use web-first assertions

Assertions do Playwright fazem auto-retry até o timeout. Nunca extraia valores manualmente.

```ts
// ✅ Web-first assertions (auto-retry, async)
await expect(page.getByRole('heading')).toHaveText('Dashboard')
await expect(page.getByRole('button')).toBeEnabled()
await expect(page).toHaveURL('/dashboard')
await expect(page.getByText('Carregando')).not.toBeVisible()

// ❌ Assertions manuais (sem retry, flaky)
const text = await page.textContent('h1')
expect(text).toBe('Dashboard')
```

### 3. Isole os testes

Cada teste deve ser independente. Não dependa de estado deixado por testes anteriores.

```ts
// ✅ Cada teste configura seu próprio estado
test('should display user profile', async ({ page }) => {
  // Setup: navegar e logar
  const email = await signIn(page)

  // Test: verificar perfil
  await page.goto('/profile')
  await expect(page.getByText(email)).toBeVisible()
})
```

### 4. Use `test.describe` para agrupar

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

### 5. Evite `waitForTimeout`

Nunca use waits fixos. Use locators e assertions que fazem auto-retry.

```ts
// ✅ Espera inteligente via assertion
await expect(page.getByRole('table')).toBeVisible()

// ✅ Espera por navegação
await page.waitForURL('/dashboard')

// ❌ Wait fixo (flaky, lento)
await page.waitForTimeout(3000)
```

### 6. Use `beforeEach` para setup repetitivo

```ts
test.describe('Dashboard', () => {
  test.beforeEach(async ({ page }) => {
    // Login antes de cada teste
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

## Padrões Avançados

### Interceptar e mockar API

```ts
test('should display users from API', async ({ page }) => {
  // Interceptar chamada à API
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

### Testar navegação e redirects

```ts
test('should redirect unauthenticated user to sign-in', async ({ page }) => {
  await page.goto('/dashboard')
  await expect(page).toHaveURL(/\/auth\/sign-in/)
})
```

### Testar responsividade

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

O modo mais poderoso para debugging. Permite ver o teste rodando, inspecionar o DOM, e fazer time travel entre steps.

```bash
pnpm test:e2e:ui
```

### Headed Mode

Ver o navegador durante a execução:

```bash
npx playwright test --headed
```

### Debug Mode

Pausar em cada step e inspecionar:

```bash
npx playwright test --debug
```

### Trace Viewer

Após falha, o Playwright gera traces automaticamente (em CI com retries). Para abrir:

```bash
npx playwright show-report
```

### Adicionar pause no código

```ts
test('debug this', async ({ page }) => {
  await page.goto('/')
  await page.pause()  // Abre o Playwright Inspector
  // ...
})
```

---

## Configuração

A configuração está em `playwright.config.ts` na raiz do monorepo. Principais opções:

| Opção | Valor | Descrição |
|---|---|---|
| `fullyParallel` | `true` | Testes rodam em paralelo |
| `forbidOnly` | `!!process.env.CI` | Falha se `.only` estiver no CI |
| `retries` | `2` em CI, `0` local | Retentativas automáticas |
| `workers` | `1` em CI, auto local | Número de workers paralelos |
| `reporter` | `'html'` | Relatório HTML |

---

## Referências

- [Playwright — Getting Started](https://playwright.dev/docs/intro)
- [Playwright — Best Practices](https://playwright.dev/docs/best-practices)
- [Playwright — Locators](https://playwright.dev/docs/locators)
- [Playwright — Assertions](https://playwright.dev/docs/test-assertions)
- [Playwright — Web Server](https://playwright.dev/docs/test-webserver)
- [Playwright — Test Configuration](https://playwright.dev/docs/test-configuration)
