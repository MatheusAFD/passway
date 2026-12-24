import { describe, expect, it } from 'vitest'
import { checkPdfFile } from './pdf-file'

const megabyte = 1024 * 1024

describe('checkPdfFile', () => {
  it.each([
    { name: 'edital.pdf', type: 'application/pdf', size: megabyte },
    { name: 'EDITAL.PDF', type: '', size: 20 * megabyte },
  ])('accepts %o', (file) => {
    expect(checkPdfFile(file)).toBeNull()
  })

  it.each([
    [{ name: 'foto.png', type: 'image/png', size: 10 }, 'Envie um arquivo PDF.'],
    [{ name: 'edital.pdf', type: 'application/pdf', size: 0 }, 'Este arquivo está vazio.'],
    [
      { name: 'edital.pdf', type: 'application/pdf', size: 20 * megabyte + 1 },
      'O PDF passa de 20 MB.',
    ],
  ])('refuses %o', (file, expected) => {
    expect(checkPdfFile(file)).toBe(expected)
  })
})
