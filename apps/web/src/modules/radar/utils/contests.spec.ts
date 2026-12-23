import type { RadarContestResponse } from '@repo/api-types'
import { describe, expect, it } from 'vitest'
import { findNeighbour, groupContests, setDecision } from './contests'

function createContest(contest: Partial<RadarContestResponse> & { id: string }) {
  return {
    name: 'Exemplo',
    organization: 'Órgão de exemplo',
    region: 'BR',
    status: 'Open',
    board: null,
    registrationEndsOn: null,
    isRegistrationOver: false,
    vacancies: null,
    salary: null,
    sourceUrl: 'https://example.com',
    isSourceOfficial: false,
    decision: null,
    ...contest,
  } satisfies RadarContestResponse
}

const getIds = (contests: RadarContestResponse[]) => contests.map(({ id }) => id)

describe('groupContests', () => {
  it('splits by decision and keeps the order it received', () => {
    const { interested, found, dismissed } = groupContests([
      createContest({ id: 'a', decision: 'Interested' }),
      createContest({ id: 'b' }),
      createContest({ id: 'c', decision: 'Dismissed' }),
      createContest({ id: 'd', decision: 'Interested' }),
      createContest({ id: 'e' }),
    ])

    expect(getIds(interested)).toEqual(['a', 'd'])
    expect(getIds(found)).toEqual(['b', 'e'])
    expect(getIds(dismissed)).toEqual(['c'])
  })

  it('keeps a closed contest only while it is an interest', () => {
    const { interested, found } = groupContests([
      createContest({ id: 'a', decision: 'Interested', isRegistrationOver: true }),
      createContest({ id: 'b', isRegistrationOver: true }),
    ])

    expect(getIds(interested)).toEqual(['a'])
    expect(found).toEqual([])
  })
})

describe('findNeighbour', () => {
  const contests = ['a', 'b', 'c'].map((id) => createContest({ id }))

  it.each([
    ['a', 'b'],
    ['b', 'c'],
    ['c', 'b'],
  ])('next to %s is %s', (id, expected) => {
    expect(findNeighbour(contests, id)?.id).toBe(expected)
  })

  it('finds nothing next to the only one', () => {
    expect(findNeighbour(contests.slice(0, 1), 'a')).toBeUndefined()
  })
})

describe('setDecision', () => {
  it('changes only the chosen contest', () => {
    const radar = {
      region: 'BR' as const,
      area: 'Any' as const,
      searchedAt: null,
      contests: [createContest({ id: 'a' }), createContest({ id: 'b' })],
    }

    const { contests } = setDecision(radar, 'b', 'Interested')

    expect(contests.map(({ decision }) => decision)).toEqual([null, 'Interested'])
  })
})
