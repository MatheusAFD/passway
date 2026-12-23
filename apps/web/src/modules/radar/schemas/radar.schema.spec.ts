import { describe, expect, it } from 'vitest'
import { radarSearchSchema } from './radar.schema'

describe('radarSearchSchema', () => {
  it('keeps a region and an area that exist', () => {
    expect(radarSearchSchema.parse({ region: 'SP', area: 'Courts' })).toEqual({
      region: 'SP',
      area: 'Courts',
    })
  })

  it('accepts an address without filters', () => {
    expect(radarSearchSchema.parse({})).toEqual({})
  })

  it.each([
    { region: 'XX', area: 'Any' },
    { region: 'toString', area: 'Any' },
    { region: 1, area: 'Any' },
  ])('ignores only the unknown filter in %j', (search) => {
    expect(radarSearchSchema.parse(search)).toEqual({ region: undefined, area: 'Any' })
  })
})
