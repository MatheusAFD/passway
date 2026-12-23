import { formatMoment } from '@/common/utils/format'
import { countDaysUntil, formatDaysLeft, formatExamDate } from '@/modules/exam-notices/utils/format'
import type { ContestDecision, RadarContestResponse } from '@repo/api-types'
import { regionNames } from './labels'

const LAST_DAYS = 7

const numberFormatter = new Intl.NumberFormat('pt-BR')

export function formatUpdate(searchedAt: string, now: Date): string {
  const moment = formatMoment(searchedAt, now).toLowerCase()
  return /^\d/.test(moment) ? `Atualizado em ${moment}` : `Atualizado ${moment}`
}

export function formatPlace({
  organization,
  region,
}: Pick<RadarContestResponse, 'organization' | 'region'>): string {
  return region === 'BR' ? organization : `${organization} · ${regionNames[region]}`
}

export function formatDeadline({
  registrationEndsOn,
  isRegistrationOver,
}: Pick<RadarContestResponse, 'registrationEndsOn' | 'isRegistrationOver'>): string {
  if (isRegistrationOver) return 'Inscrições encerradas'
  return registrationEndsOn
    ? `Inscrições até ${formatExamDate(registrationEndsOn)}`
    : 'Prazo não informado'
}

export function formatLastDays(registrationEndsOn: string | null, today: string): string | null {
  if (!registrationEndsOn) return null

  const days = countDaysUntil(registrationEndsOn, today)
  if (days < 0 || days > LAST_DAYS) return null
  return days === 0 ? 'Último dia' : formatDaysLeft(registrationEndsOn, today)
}

export function formatOffer({
  vacancies,
  salary,
  board,
}: Pick<RadarContestResponse, 'vacancies' | 'salary' | 'board'>): string {
  const openings =
    vacancies !== null &&
    `${numberFormatter.format(vacancies)} ${vacancies === 1 ? 'vaga' : 'vagas'}`
  return [openings, salary, board].filter(Boolean).join(' · ')
}

export function getSourceHost(sourceUrl: string): string {
  return new URL(sourceUrl).host.replace(/^www\./, '')
}

export function describeMove(
  { name, decision: previous }: Pick<RadarContestResponse, 'name' | 'decision'>,
  decision: ContestDecision | null,
): string {
  if (decision === 'Interested') return `${name} entrou nos seus interesses.`
  if (decision === 'Dismissed') return `${name} foi para os dispensados.`
  return previous === 'Interested'
    ? `${name} saiu dos seus interesses.`
    : `${name} voltou para os resultados.`
}
