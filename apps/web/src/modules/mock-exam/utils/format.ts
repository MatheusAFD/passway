import { formatDuration } from '@/modules/study-plan/utils/format'

const SECONDS_PER_MINUTE = 60
export const FINAL_SECONDS = 10 * SECONDS_PER_MINUTE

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
  if (seconds > FINAL_SECONDS) return formatDuration(Math.ceil(seconds / SECONDS_PER_MINUTE))
  const rest = String(seconds % SECONDS_PER_MINUTE).padStart(2, '0')
  return `${Math.floor(seconds / SECONDS_PER_MINUTE)}:${rest}`
}

export function formatNumber(value: number): string {
  return numberFormatter.format(value)
}

export function formatPoints(points: number): string {
  return `${formatNumber(points)} ${points === 1 ? 'ponto' : 'pontos'}`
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

export function formatStartDate(startedAt: string): string {
  return dateFormatter.format(new Date(startedAt))
}
