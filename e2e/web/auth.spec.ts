import { expect, test } from '@playwright/test'
import { openAccountMenu } from './support/account'
import { requestLink, signIn, uniqueEmail } from './support/auth'

test('visitor is sent to sign in', async ({ page }) => {
  await page.goto('/dashboard')

  await expect(page).toHaveURL('/auth/sign-in')
})

test('invalid email is explained', async ({ page }) => {
  await page.goto('/auth/sign-in')
  await page.getByLabel('E-mail').fill('ana')
  await page.getByRole('button', { name: 'Receber link' }).click()

  await expect(page.getByText('E-mail inválido')).toBeVisible()
})

test('signs in with the emailed link and stays signed in', async ({ page }) => {
  const email = await signIn(page)

  await page.reload()

  await expect(page).toHaveURL('/dashboard')
  await expect(page.getByRole('button', { name: 'Sua conta' })).toContainText(email)
})

test('opening the link hides the token and does not use it up', async ({ page }) => {
  const link = await requestLink(page, uniqueEmail())
  await page.goto(link)
  await expect(page.getByRole('button', { name: 'Entrar' })).toBeEnabled()
  expect(page.url()).not.toContain('token')

  await page.goto('/')
  await page.goto(link)
  await page.getByRole('button', { name: 'Entrar' }).click()

  await expect(page).toHaveURL('/dashboard')
})

test('used link offers another one', async ({ browser, page }) => {
  const link = await requestLink(page, uniqueEmail())
  await page.goto(link)
  await page.getByRole('button', { name: 'Entrar' }).click()
  await expect(page).toHaveURL('/dashboard')

  const otherPage = await (await browser.newContext()).newPage()
  await otherPage.goto(link)
  await otherPage.getByRole('button', { name: 'Entrar' }).click()

  await expect(otherPage.getByText('Este link venceu ou já foi usado.')).toBeVisible()
  await otherPage.getByRole('link', { name: 'Pedir outro link' }).click()
  await expect(otherPage).toHaveURL('/auth/sign-in')
})

test('signing out closes the session, even with the back button', async ({ page }) => {
  await signIn(page)
  const menu = await openAccountMenu(page)
  await menu.getByRole('menuitem', { name: 'Sair' }).click()
  await expect(page).toHaveURL('/auth/sign-in')

  await page.goBack()

  await expect(page.getByRole('heading', { name: 'Qual prova você quer fazer?' })).toBeHidden()
  await page.goto('/dashboard')
  await expect(page).toHaveURL('/auth/sign-in')
})

test('api failure shows an error instead of the sign in page', async ({ page }) => {
  await page.goto(await requestLink(page, uniqueEmail()))
  await page.route('**/api/auth/me', (route) => route.abort())

  await page.getByRole('button', { name: 'Entrar' }).click()

  await expect(page.getByRole('heading', { name: 'Algo não funcionou por aqui' })).toBeVisible()
  await page.unroute('**/api/auth/me')
  await page.getByRole('button', { name: 'Tentar de novo' }).click()
  await expect(page.getByRole('heading', { name: 'Qual prova você quer fazer?' })).toBeVisible()
})
