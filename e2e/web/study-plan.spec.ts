import { expect, test } from '@playwright/test'
import { signIn } from './support/auth'
import { chooseExamNotice } from './support/exam-notice'
import { addWholeWeek, planWholeWeek, weekDays } from './support/routine'

function weekDayFromToday(days: number) {
  const date = new Date(Date.now() + days * 24 * 60 * 60 * 1000)
  const name = date.toLocaleDateString('en-US', { weekday: 'long', timeZone: 'America/Sao_Paulo' })
  const names = ['Sunday', 'Monday', 'Tuesday', 'Wednesday', 'Thursday', 'Friday', 'Saturday']
  return weekDays[names.indexOf(name)]
}

test('tells the routine, gets a week and completes a session', async ({ page }) => {
  await signIn(page)
  await chooseExamNotice(page, /Exemplo: Técnico Administrativo/)
  await page.getByRole('link', { name: 'Passway' }).click()
  await page.getByRole('link', { name: 'Contar minha rotina' }).click()

  await expect(page.getByLabel('Data da prova')).toHaveValue('2027-06-14')
  await addWholeWeek(page)
  await expect(page.getByText('Isso dá 167h53 por semana.')).toBeVisible()

  const restrictions = page.getByRole('region', { name: 'O que atrapalha?' })
  const busyDay = weekDayFromToday(1)
  await restrictions.getByRole('checkbox', { name: busyDay }).check()
  await restrictions.getByRole('checkbox', { name: 'O dia todo' }).check()
  await restrictions.getByRole('button', { name: 'Adicionar restrição' }).click()
  await expect(restrictions.getByText('o dia todo', { exact: false }).first()).toBeVisible()
  await expect(page.getByText('Isso dá 143h54 por semana.')).toBeVisible()
  await page.getByRole('button', { name: 'Montar minha semana' }).click()

  await expect(page.getByRole('heading', { name: 'Sua semana' })).toBeVisible()
  await expect(page.getByText(/^Até 14\/06\/2027 você tem cerca de/)).toBeVisible()
  await expect(
    page.getByRole('region', { name: new RegExp(`^${busyDay},`) }).getByRole('listitem'),
  ).toHaveCount(0)
  const today = page.getByRole('region', { name: /^Hoje, / })
  const completed = today.getByRole('button', { name: /^Desfazer: / })
  await today
    .getByRole('button', { name: /^Estudar: / })
    .first()
    .click()
  await expect(page).toHaveURL(/\/study-plan\/sessions\//)
  await page.goBack()

  await today
    .getByRole('button', { name: /^Concluí: / })
    .first()
    .click()
  await expect(completed).toHaveCount(1)
  await page.reload()
  await expect(completed).toHaveCount(1)
  await completed.click()
  await expect(completed).toHaveCount(0)

  await page.getByRole('link', { name: 'Mudar rotina' }).click()
  await expect(page.getByText('00:00 às 23:59')).toHaveCount(7)
  await expect(page.getByText('Isso dá 143h54 por semana.')).toBeVisible()

  await page.getByRole('link', { name: 'Passway' }).click()
  await expect(page.getByRole('region', { name: 'Sessões de hoje' })).toBeVisible()
  await expect(page.getByRole('link', { name: 'Ver minha semana' })).toBeVisible()
})

test('plans without a date when the exam notice has none, and with one later', async ({ page }) => {
  await signIn(page)
  await chooseExamNotice(page, /Exemplo: Analista Judiciário/)
  await page.goto('/study-plan')
  await page.getByRole('link', { name: 'Contar minha rotina' }).click()

  await expect(page.getByLabel('Data da prova')).toHaveValue('')
  await page.getByRole('button', { name: 'Montar minha semana' }).click()
  await expect(page.getByText('Adicione ao menos um horário livre')).toBeVisible()

  await addWholeWeek(page)
  await page.getByRole('button', { name: 'Montar minha semana' }).click()
  await expect(page.getByRole('heading', { name: 'Sua semana' })).toBeVisible()
  await expect(page.getByRole('button', { name: /^Estudar: / }).first()).toBeVisible()

  await page.getByRole('link', { name: 'Mudar rotina' }).click()
  const year = new Date().getFullYear() + 1
  await page.getByLabel('Data da prova').fill(`${year}-12-31`)
  await page.getByRole('button', { name: 'Montar minha semana' }).click()

  await expect(page.getByText(new RegExp(`^Até 31/12/${year} você tem`))).toBeVisible()
})

test('takes the date of each exam when studying for two', async ({ page }) => {
  await signIn(page)
  await chooseExamNotice(page, /Exemplo: Técnico Administrativo/)
  await chooseExamNotice(page, /Exemplo: Analista Judiciário/)
  await page.goto('/study-plan/routine')
  await addWholeWeek(page)

  await expect(page.getByLabel('Data da prova Exemplo: Técnico')).toHaveValue('2027-06-14')
  await page.getByLabel('Data da prova Exemplo: Analista').fill('2027-08-22')
  await page.getByRole('button', { name: 'Montar minha semana' }).click()

  await expect(page.getByText(/^Até 14\/06\/2027 você tem/)).toBeVisible()
  await expect(page.getByText(/^Até 22\/08\/2027 você tem/)).toBeVisible()
  await page.goto('/study-plan/routine')
  await expect(page.getByLabel('Data da prova Exemplo: Analista')).toHaveValue('2027-08-22')
})

test('shows why the api refused the exam date', async ({ page }) => {
  await signIn(page)
  await chooseExamNotice(page, /Exemplo: Técnico Administrativo/)
  await page.goto('/study-plan/routine')
  await addWholeWeek(page)
  await page.getByLabel('Data da prova').fill(`${new Date().getFullYear() + 10}-01-01`)
  await page.getByRole('button', { name: 'Montar minha semana' }).click()

  await expect(page.getByRole('alert')).toHaveText(
    'Não deu para salvar sua rotina. Escolha uma data nos próximos 5 anos.',
  )
})

test('adds a restriction on a single date and removes it', async ({ page }) => {
  await signIn(page)
  await chooseExamNotice(page, /Exemplo: Técnico Administrativo/)
  await page.goto('/study-plan/routine')
  const restrictions = page.getByRole('region', { name: 'O que atrapalha?' })

  await restrictions.getByRole('combobox', { name: 'Quando acontece' }).click()
  await page.getByRole('option', { name: 'Em uma data' }).click()
  await restrictions.getByLabel('Data').fill('2027-01-04')
  await restrictions.getByLabel('Das').fill('14:00')
  await restrictions.getByLabel('Às').fill('16:00')
  await restrictions.getByRole('button', { name: 'Adicionar restrição' }).click()
  await expect(restrictions.getByText('14:00 às 16:00')).toBeVisible()

  await restrictions.getByRole('button', { name: 'Remover 04/01/2027, 14:00 às 16:00' }).click()
  await expect(restrictions.getByText('14:00 às 16:00')).toBeHidden()
})

test('asks for an exam notice before planning', async ({ page }) => {
  await signIn(page)

  for (const path of ['/study-plan', '/study-plan/routine']) {
    await page.goto(path)
    await expect(page.getByRole('heading', { name: 'Qual prova você quer fazer?' })).toBeVisible()
  }
})

test('adds one free time after another without leftover errors', async ({ page }) => {
  await signIn(page)
  await chooseExamNotice(page, /Exemplo: Técnico Administrativo/)
  await page.goto('/study-plan/routine')
  const availability = page.getByRole('region', { name: 'Quando você consegue estudar?' })

  for (const day of ['Segunda', 'Quarta']) {
    await availability.getByRole('checkbox', { name: day }).check()
    await availability.getByLabel('Das', { exact: true }).fill('19:00')
    await availability.getByLabel('Às', { exact: true }).fill('20:30')
    await availability.getByRole('button', { name: 'Adicionar horário' }).click()
    await expect(
      availability.getByRole('button', { name: `Remover ${day}, 19:00 às 20:30` }),
    ).toBeVisible()
    await expect(availability.getByRole('checkbox', { name: day })).not.toBeChecked()
    await expect(availability.getByRole('alert')).toHaveCount(0)
  }

  await availability.getByRole('checkbox', { name: 'Quarta' }).check()
  await availability.getByLabel('Das', { exact: true }).fill('20:00')
  await availability.getByLabel('Às', { exact: true }).fill('21:00')
  await availability.getByRole('button', { name: 'Adicionar horário' }).click()
  await expect(
    availability.getByText('Esse horário cruza com outro que você já marcou'),
  ).toBeVisible()
})

test('adds one restriction after another without leftover errors', async ({ page }) => {
  await signIn(page)
  await chooseExamNotice(page, /Exemplo: Técnico Administrativo/)
  await page.goto('/study-plan/routine')
  const restrictions = page.getByRole('region', { name: 'O que atrapalha?' })

  for (const day of ['Quinta', 'Sexta']) {
    await restrictions.getByRole('checkbox', { name: day }).check()
    await restrictions.getByLabel('Das', { exact: true }).fill('14:00')
    await restrictions.getByLabel('Às', { exact: true }).fill('16:00')
    await restrictions.getByRole('button', { name: 'Adicionar restrição' }).click()
    await expect(
      restrictions.getByRole('button', {
        name: `Remover Toda ${day.toLowerCase()}, 14:00 às 16:00`,
      }),
    ).toBeVisible()
    await expect(restrictions.getByRole('checkbox', { name: day })).not.toBeChecked()
    await expect(restrictions.getByRole('alert')).toHaveCount(0)
  }
})

test('saving the routine keeps a day off taken after opening it', async ({ page }) => {
  await signIn(page)
  await chooseExamNotice(page, /Exemplo: Técnico Administrativo/)
  await planWholeWeek(page)
  await page.getByRole('link', { name: 'Mudar rotina' }).click()
  await expect(page.getByText('00:00 às 23:59')).toHaveCount(7)
  await page.getByRole('link', { name: 'Semana' }).click()
  await page.getByRole('button', { name: /^Tirar folga: Hoje, / }).click()
  await page.getByRole('button', { name: 'Confirmar folga' }).click()
  await expect(page.getByText('Folga. Descanse.')).toBeVisible()

  await page.getByRole('link', { name: 'Mudar rotina' }).click()
  await expect(page.getByRole('button', { name: /^Remover .*, o dia todo$/ })).toBeVisible()
  await page.getByRole('button', { name: 'Montar minha semana' }).click()

  await expect(page.getByText('Folga. Descanse.')).toBeVisible()
})
