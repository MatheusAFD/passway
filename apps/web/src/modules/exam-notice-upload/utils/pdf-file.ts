export const MAX_PDF_MEGABYTES = 20

export function checkPdfFile({ name, type, size }: Pick<File, 'name' | 'type' | 'size'>) {
  if (type !== 'application/pdf' && !name.toLowerCase().endsWith('.pdf')) {
    return 'Envie um arquivo PDF.'
  }
  if (size === 0) return 'Este arquivo está vazio.'
  if (size > MAX_PDF_MEGABYTES * 1024 * 1024) return `O PDF passa de ${MAX_PDF_MEGABYTES} MB.`
  return null
}
