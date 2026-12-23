const percentFormatter = new Intl.NumberFormat('pt-BR', {
  style: 'percent',
  maximumFractionDigits: 0,
})

const dateFormatter = new Intl.DateTimeFormat('pt-BR', {
  dateStyle: 'short',
  timeZone: 'America/Sao_Paulo',
})

export function formatQuestionCount(count: number): string {
  return `${count} ${count === 1 ? 'questão' : 'questões'}`
}

export function formatScoreShare(score: number, maxScore: number): string {
  return percentFormatter.format(maxScore === 0 ? 0 : Math.floor((score * 100) / maxScore) / 100)
}

export function formatShortDate(instant: string): string {
  return dateFormatter.format(new Date(instant))
}
