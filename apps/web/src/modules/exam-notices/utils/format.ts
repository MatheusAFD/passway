const percentFormatter = new Intl.NumberFormat('pt-BR', {
  style: 'percent',
  maximumFractionDigits: 1,
})

export function formatExamDate(date: string | null): string {
  return date ? date.split('-').reverse().join('/') : 'Data a definir'
}

export function formatExamShare(share: number): string {
  return percentFormatter.format(share)
}
