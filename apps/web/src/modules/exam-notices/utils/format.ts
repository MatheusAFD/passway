const MILLISECONDS_PER_DAY = 24 * 60 * 60 * 1000

const percentFormatter = new Intl.NumberFormat('pt-BR', {
  style: 'percent',
  maximumFractionDigits: 1,
})

export function formatExamDate(date: string | null): string {
  return date ? date.split('-').reverse().join('/') : 'data a definir'
}

export function countDaysUntil(date: string, today: string): number {
  return Math.round((Date.parse(date) - Date.parse(today)) / MILLISECONDS_PER_DAY)
}

export function formatDaysLeft(date: string | null, today: string): string {
  if (!date) return 'Data a definir'

  const days = countDaysUntil(date, today)
  if (days < 0) return 'Já passou'
  if (days === 0) return 'É hoje'
  return days === 1 ? 'Falta 1 dia' : `Faltam ${days} dias`
}

export function formatExamShare(share: number): string {
  return percentFormatter.format(share)
}
