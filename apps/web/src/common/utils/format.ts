const percentFormatter = new Intl.NumberFormat('pt-BR', {
  style: 'percent',
  maximumFractionDigits: 0,
})

export function formatQuestionCount(count: number): string {
  return `${count} ${count === 1 ? 'questão' : 'questões'}`
}

export function formatScoreShare(score: number, maxScore: number): string {
  // Rounded down so that a single mistake never shows as 100%.
  return percentFormatter.format(maxScore === 0 ? 0 : Math.floor((score * 100) / maxScore) / 100)
}
