import { type Page, expect, test } from '@playwright/test'
import { openAccountMenu } from './support/account'
import { signIn } from './support/auth'

const isDark = (page: Page) =>
  page.evaluate(() => document.documentElement.classList.contains('dark'))

test('a chosen theme is there from the first paint and wins over the system', async ({ page }) => {
  const problems: string[] = []
  page.on('pageerror', ({ message }) => problems.push(message))
  page.on('console', (message) => {
    if (message.type() === 'error' && /hydrat/i.test(message.text())) problems.push(message.text())
  })
  await page.emulateMedia({ colorScheme: 'light' })
  await signIn(page)
  expect(await isDark(page)).toBe(false)

  const menu = await openAccountMenu(page)
  await menu.getByRole('menuitemradio', { name: 'Escuro' }).click()
  await expect(menu.getByRole('menuitemradio', { name: 'Escuro' })).toBeChecked()
  expect(await isDark(page)).toBe(true)

  await page.addInitScript(() => {
    new MutationObserver((_, observer) => {
      if (!document.body) return
      document.documentElement.dataset.firstPaint = document.documentElement.className
      observer.disconnect()
    }).observe(document, { childList: true, subtree: true })
  })
  await page.reload()
  await expect(page.locator('html')).toHaveAttribute('data-first-paint', /dark/)
  await openAccountMenu(page)
  expect(problems).toEqual([])
})

test('the theme follows the system until the person chooses one', async ({ page }) => {
  await page.emulateMedia({ colorScheme: 'dark' })
  await page.goto('/')
  await expect.poll(() => isDark(page)).toBe(true)

  await page.emulateMedia({ colorScheme: 'light' })
  await expect.poll(() => isDark(page)).toBe(false)
})

test('the account menu works with the keyboard alone', async ({ page }) => {
  await signIn(page)
  const menu = await openAccountMenu(page)
  await page.keyboard.press('Escape')
  await expect(menu).toBeHidden()
  await expect(page.getByRole('button', { name: 'Sua conta' })).toBeFocused()

  await page.keyboard.press('Enter')
  await expect(menu.getByRole('menuitem', { name: 'Rotina' })).toBeFocused()
  await page.keyboard.press('End')
  await expect(menu.getByRole('menuitem', { name: 'Sair' })).toBeFocused()
  await page.keyboard.press('ArrowDown')
  await expect(menu.getByRole('menuitem', { name: 'Rotina' })).toBeFocused()
  await page.keyboard.press('ArrowDown')
  await page.keyboard.press('Enter')
  await expect(page).toHaveURL('/ai-accounts')
})

for (const [device, viewport] of Object.entries({
  desktop: { width: 1440, height: 900 },
  phone: { width: 375, height: 812 },
})) {
  test(`every place is one step away on a ${device}`, async ({ page }) => {
    await page.setViewportSize(viewport)
    await signIn(page)
    const nav = page.getByRole('navigation', { name: 'Principal' })

    for (const [name, url] of [
      ['Praticar', '/practice'],
      ['Simulados', '/mock-exams'],
      ['Editais', '/exam-notices'],
      ['Semana', '/study-plan'],
      ['Hoje', '/dashboard'],
    ] as const) {
      const place = nav.getByRole('link', { name, exact: true })
      await expect(place).toBeInViewport({ ratio: 1 })
      await place.click()
      await expect(page).toHaveURL(url)
      await expect(place).toHaveAttribute('aria-current', 'page')
    }
  })
}

for (const { screen, width, height } of [
  { screen: 'desktop', width: 1280, height: 800 },
  { screen: 'phone', width: 390, height: 844 },
]) {
  test(`the ${screen} menu highlights the page that is open`, async ({ page }) => {
    await page.setViewportSize({ width, height })
    await signIn(page)
    const menu = page.getByRole('navigation', { name: 'Principal' })

    for (const link of await menu.getByRole('link').all()) {
      await link.click()
      await expect(link).toHaveAttribute('aria-current', 'page')
      await expect(async () => {
        const highlight = await menu.locator('[aria-hidden="true"]').first().boundingBox()
        const target = await link.boundingBox()
        if (!highlight || !target) throw new Error('The menu is not on the screen')
        const x = highlight.x + highlight.width / 2
        const y = highlight.y + highlight.height / 2
        expect(x).toBeGreaterThan(target.x)
        expect(x).toBeLessThan(target.x + target.width)
        expect(y).toBeGreaterThan(target.y)
        expect(y).toBeLessThan(target.y + target.height)
      }).toPass({ timeout: 5000 })
    }
  })
}
