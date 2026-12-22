import { randomUUID } from 'node:crypto'
import { type APIRequestContext, type Page, expect } from '@playwright/test'

const mailpitUrl = 'http://localhost:8025'

export function uniqueEmail() {
  return `${randomUUID()}@example.com`
}

export async function readLoginLink(request: APIRequestContext, email: string) {
  let messageId: string | undefined
  await expect(async () => {
    const response = await request.get(`${mailpitUrl}/api/v1/search`, {
      params: { query: `to:"${email}"` },
    })
    const { messages }: { messages: { ID: string }[] } = await response.json()
    messageId = messages[0]?.ID
    expect(messageId).toBeDefined()
  }).toPass({ timeout: 10_000 })

  const response = await request.get(`${mailpitUrl}/api/v1/message/${messageId}`)
  const { Text: text }: { Text: string } = await response.json()
  const link = /https?:\S+#token=\S+/.exec(text)?.[0]
  if (!link) throw new Error('The email has no login link')
  return link
}

export async function requestLink(page: Page, email: string) {
  await page.goto('/auth/sign-in')
  await page.getByLabel('E-mail').fill(email)
  await page.getByRole('button', { name: 'Receber link' }).click()
  await expect(page.getByText(`Enviamos um link para ${email}`)).toBeVisible()
  return readLoginLink(page.request, email)
}

export async function signIn(page: Page, email = uniqueEmail()) {
  await page.goto(await requestLink(page, email))
  await page.getByRole('button', { name: 'Entrar' }).click()
  await expect(page).toHaveURL('/dashboard')
  return email
}
