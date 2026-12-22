import { formatDuration } from '@/modules/study-plan/utils/format'
import type { MockExamResultResponse } from '@repo/api-types'

const SECONDS_PER_MINUTE = 60
export const FINAL_SECONDS = 10 * SECONDS_PER_MINUTE
const STARTS_WITH_ONE = /^(1h|1:|0:01)/

const numberFormatter = new Intl.NumberFormat('pt-BR', { maximumFractionDigits: 2 })
const percentFormatter = new Intl.NumberFormat('pt-BR', {
  style: 'percent',
  maximumFractionDigits: 0,
})
const dateFormatter = new Intl.DateTimeFormat('pt-BR', {
  dateStyle: 'short',
  timeZone: 'America/Sao_Paulo',
})

export function formatTimeLeft(seconds: number): string {
  const time = formatClock(seconds)
  return `${STARTS_WITH_ONE.test(time) ? 'falta' : 'faltam'} ${time}`
}

export function formatNumber(value: number): string {
  return numberFormatter.format(value)
}

export function formatPoints(points: number): string {
  return `${formatNumber(points)} ${Math.abs(points) === 1 ? 'ponto' : 'pontos'}`
}

export function formatScoreShare(points: number, maxPoints: number): string {
  // Rounded down so that a single mistake never shows as 100%.
  return percentFormatter.format(maxPoints === 0 ? 0 : Math.floor((points * 100) / maxPoints) / 100)
}

export function formatQuestionCount(count: number): string {
  return `${count} ${count === 1 ? 'questão' : 'questões'}`
}

export function formatPenalty(penalty: number): string {
  if (penalty === 0) return 'errada não desconta'
  return `errada desconta ${formatNumber(penalty)} ${penalty > 1 ? 'pontos' : 'ponto'}`
}

export function formatMinimum({
  points,
  minimumPoints,
  reachedMinimum,
}: Pick<MockExamResultResponse, 'points' | 'minimumPoints' | 'reachedMinimum'>): string {
  if (!reachedMinimum && minimumPoints !== null && points >= minimumPoints) {
    return 'Abaixo do mínimo do edital em pelo menos uma parte da prova.'
  }
  const minimum = minimumPoints === null ? '' : ` (${formatNumber(minimumPoints)})`
  return `${reachedMinimum ? 'Acima' : 'Abaixo'} do mínimo do edital${minimum}.`
}

export function formatStartDate(startedAt: string): string {
  return dateFormatter.format(new Date(startedAt))
}

function formatClock(seconds: number): string {
  if (seconds > FINAL_SECONDS) return formatDuration(Math.ceil(seconds / SECONDS_PER_MINUTE))
  const rest = String(seconds % SECONDS_PER_MINUTE).padStart(2, '0')
  return `${Math.floor(seconds / SECONDS_PER_MINUTE)}:${rest}`
}
