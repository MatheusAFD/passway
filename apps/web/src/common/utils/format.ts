const percentFormatter = new Intl.NumberFormat('pt-BR', {
  style: 'percent',
  maximumFractionDigits: 0,
})

const dateFormatter = new Intl.DateTimeFormat('pt-BR', {
  dateStyle: 'short',
  timeZone: 'America/Sao_Paulo',
})

const timeFormatter = new Intl.DateTimeFormat('pt-BR', {
  timeStyle: 'short',
  timeZone: 'America/Sao_Paulo',
})

const MILLISECONDS_PER_DAY = 24 * 60 * 60 * 1000

export function formatQuestionCount(count: number): string {
  return `${count} ${count === 1 ? 'questão' : 'questões'}`
}

export function formatScoreShare(score: number, maxScore: number): string {
  return percentFormatter.format(maxScore === 0 ? 0 : Math.floor((score * 100) / maxScore) / 100)
}

export function formatShortDate(instant: string): string {
  return dateFormatter.format(new Date(instant))
}

export function formatMoment(instant: string, now: Date): string {
  const day = formatShortDate(instant)
  const yesterday = new Date(now.getTime() - MILLISECONDS_PER_DAY)
  const time = timeFormatter.format(new Date(instant))
  if (day === dateFormatter.format(now)) return `Hoje às ${time}`
  if (day === dateFormatter.format(yesterday)) return `Ontem às ${time}`
  return `${day} às ${time}`
}
