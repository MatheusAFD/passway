import { type Page, expect, test } from '@playwright/test'
import type {
  AiAccountStatus,
  AiAccountsResponse,
  SelectAiAccountRequest,
} from '../../packages/api-types/src'
import { openAccountMenu } from './support/account'
import { signIn } from './support/auth'

const accountsUrl = '**/api/ai-accounts'
const selectedUrl = '**/api/ai-accounts/selected'

function describeAccounts(claude: AiAccountStatus, chatGpt: AiAccountStatus): AiAccountsResponse {
  return {
    isEnabled: true,
    selected: null,
    accounts: [
      { provider: 'Claude', status: claude },
      { provider: 'ChatGpt', status: chatGpt },
    ],
  }
}

async function answerWith(page: Page, accounts: AiAccountsResponse) {
  await page.route(accountsUrl, (route) => route.fulfill({ json: accounts }))
  await page.route(selectedUrl, (route) => {
    const { provider }: SelectAiAccountRequest = route.request().postDataJSON()
    accounts.selected = provider
    return route.fulfill({ status: 204 })
  })
}

test('explains how to turn subscriptions on when they are off', async ({ page }) => {
  await signIn(page)

  const menu = await openAccountMenu(page)
  await menu.getByRole('menuitem', { name: 'Conectar IA' }).click()

  await expect(page).toHaveURL('/ai-accounts')
  await expect(page.getByRole('heading', { name: 'Conectar IA' })).toBeVisible()
  await expect(
    page.getByRole('heading', { name: 'O uso das suas assinaturas está desligado' }),
  ).toBeVisible()
  await expect(
    page.getByText('dotnet user-secrets --id passway-api set Tutor:Provider Subscription'),
  ).toBeVisible()
  await expect(page.getByRole('radio')).toHaveCount(0)
})

test('picks a connected account and keeps the choice', async ({ page }) => {
  await answerWith(page, describeAccounts('Connected', 'SignedOut'))
  await signIn(page)
  await page.goto('/ai-accounts')
  const claude = page.getByRole('radio', { name: 'Claude Conectado' })
  await expect(claude).not.toBeChecked()

  const saved = page.waitForRequest(selectedUrl)
  await claude.click()

  expect((await saved).postDataJSON()).toEqual({ provider: 'Claude' })
  await expect(claude).toBeChecked()
  await expect(page.getByText('As respostas só funcionam depois de conectar.')).toBeHidden()
  await page.reload()
  await expect(claude).toBeChecked()
})

test('picks with the keyboard an account that is not connected yet', async ({ page }) => {
  await answerWith(page, { ...describeAccounts('Connected', 'SignedOut'), selected: 'Claude' })
  await signIn(page)
  await page.goto('/ai-accounts')
  await page.getByRole('radio', { name: 'Claude Conectado' }).focus()

  await page.keyboard.press('ArrowDown')

  const chatGpt = page.getByRole('radio', { name: 'ChatGPT Falta entrar' })
  await expect(chatGpt).toBeChecked()
  await expect(chatGpt).toBeFocused()
  await expect(page.getByText('As respostas só funcionam depois de conectar.')).toBeVisible()
})

test('shows and copies the command for what is missing', async ({ page, context }) => {
  await context.grantPermissions(['clipboard-read', 'clipboard-write'])
  await answerWith(page, describeAccounts('NotInstalled', 'NotSubscription'))
  await signIn(page)
  await page.goto('/ai-accounts')
  await expect(page.getByRole('radio', { name: 'Claude Falta instalar' })).toBeVisible()
  await expect(page.getByRole('radio', { name: 'ChatGPT Entrou sem assinatura' })).toBeVisible()
  await expect(page.getByText('brew install --cask claude-code')).toBeVisible()

  await page.getByRole('button', { name: 'Copiar: codex login' }).click()

  await expect(page.getByRole('button', { name: 'Copiado: codex login' })).toBeVisible()
  expect(await page.evaluate(() => navigator.clipboard.readText())).toBe('codex login')
})

test('checks again after signing in from the terminal', async ({ page }) => {
  await answerWith(page, describeAccounts('SignedOut', 'NotInstalled'))
  await signIn(page)
  await page.goto('/ai-accounts')
  await expect(page.getByRole('radio', { name: 'Claude Falta entrar' })).toBeVisible()
  const { promise: checked, resolve: finishCheck } = Promise.withResolvers<void>()
  await page.route(accountsUrl, async (route) => {
    await checked
    await route.fulfill({ json: describeAccounts('Connected', 'NotInstalled') })
  })

  await page.getByRole('button', { name: 'Verificar de novo' }).click()

  await expect(page.getByRole('button', { name: 'Verificando…' })).toBeVisible()
  finishCheck()
  await expect(page.getByRole('radio', { name: 'Claude Conectado' })).toBeVisible()
  await expect(page.getByRole('button', { name: 'Verificar de novo' })).toBeVisible()
  await expect(page.getByText('claude auth login --claudeai')).toBeHidden()
})

test('goes back to the saved choice when the new one cannot be saved', async ({ page }) => {
  await answerWith(page, { ...describeAccounts('Connected', 'Connected'), selected: 'Claude' })
  await signIn(page)
  await page.goto('/ai-accounts')
  await page.route(selectedUrl, (route) => route.abort())

  await page.getByRole('radio', { name: 'ChatGPT Conectado' }).click()

  await expect(page.getByRole('alert')).toHaveText(
    'Não deu para salvar a escolha. Tente de novo em instantes.',
  )
  await expect(page.getByRole('radio', { name: 'Claude Conectado' })).toBeChecked()
})

test('explains a failure and tries again', async ({ page }) => {
  await signIn(page)
  await page.route(accountsUrl, (route) => route.abort())
  await page.goto('/ai-accounts')
  await expect(page.getByRole('heading', { name: 'Algo não funcionou por aqui' })).toBeVisible({
    timeout: 15_000,
  })
  await page.unroute(accountsUrl)

  await page.getByRole('button', { name: 'Tentar de novo' }).click()

  await expect(page.getByRole('heading', { name: 'Conectar IA' })).toBeVisible()
})

test('fits on a phone', async ({ page }) => {
  await page.setViewportSize({ width: 375, height: 667 })
  await answerWith(page, describeAccounts('NotInstalled', 'NotSubscription'))
  await signIn(page)
  await page.goto('/ai-accounts')
  await expect(page.getByRole('radio')).toHaveCount(2)

  const menu = await openAccountMenu(page)
  await expect(menu.getByRole('menuitem', { name: 'Sair' })).toBeInViewport({ ratio: 1 })
  expect(
    await page.evaluate(
      () => document.documentElement.scrollWidth - document.documentElement.clientWidth,
    ),
  ).toBe(0)
})
