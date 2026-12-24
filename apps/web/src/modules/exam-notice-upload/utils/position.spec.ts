import { describe, expect, it } from 'vitest'
import { OTHER_POSITION, checkPosition } from './position'

const manual = { choice: OTHER_POSITION, name: ' Analista ', firstPage: '3', lastPage: '9' }

describe('checkPosition', () => {
  it('sends only the number of a listed position', () => {
    expect(checkPosition({ ...manual, choice: '2' }, 10)).toEqual({
      request: { positionNumber: 2, positionName: null, firstPage: null, lastPage: null },
    })
  })

  it('sends the name and the pages of a position that is not listed', () => {
    expect(checkPosition(manual, 10)).toEqual({
      request: { positionNumber: null, positionName: 'Analista', firstPage: 3, lastPage: 9 },
    })
  })

  it('asks for a position', () => {
    expect(checkPosition({ ...manual, choice: '' }, 10)).toEqual({
      errors: { choice: 'Escolha o seu cargo.' },
    })
  })

  it.each([
    [{ name: 'A' }, { name: 'Escreva o nome do cargo.' }],
    [{ firstPage: '0' }, { firstPage: 'Use um número de 1 a 10.' }],
    [{ lastPage: '11' }, { lastPage: 'Use um número de 1 a 10.' }],
    [{ lastPage: '2' }, { lastPage: 'A última página vem depois da primeira.' }],
    [{ firstPage: '' }, { firstPage: 'Use um número de 1 a 10.' }],
  ])('refuses %o', (change, errors) => {
    expect(checkPosition({ ...manual, ...change }, 10)).toEqual({ errors })
  })
})
