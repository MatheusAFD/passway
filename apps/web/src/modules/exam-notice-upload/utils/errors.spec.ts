import { describe, expect, it } from 'vitest'
import { explainError, isAboutAiAccount } from './errors'

describe('explainError', () => {
  it.each([
    [{ status: 422, detail: 'Este PDF só tem imagens.' }, 'Este PDF só tem imagens.'],
    [{ status: 500, detail: 'Unknown error' }, 'Tente de novo.'],
    [{ status: 422 }, 'Tente de novo.'],
    [{ status: 422, detail: 'One or more errors', errors: { Name: ['x'] } }, 'Tente de novo.'],
    [{}, 'Tente de novo.'],
  ])('explains %o', (error, expected) => {
    expect(explainError(error, [422], 'Tente de novo.')).toBe(expected)
  })
})

describe('isAboutAiAccount', () => {
  it.each([
    [{ status: 409, detail: 'Escolha qual IA vai comparar em "Conectar IA".' }, true],
    [{ status: 409, detail: 'Este edital mudou em outra aba.' }, false],
    [{ status: 429, detail: 'Troque de IA em "Conectar IA".' }, false],
  ])('reads %o', (error, expected) => {
    expect(isAboutAiAccount(error)).toBe(expected)
  })
})
