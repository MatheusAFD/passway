import { describe, expect, it } from 'vitest'
import { groupRoutineTimes } from './routine-groups'

describe('groupRoutineTimes', () => {
  it('puts the times of a day together, from Monday on, and keeps where each one was', () => {
    const groups = groupRoutineTimes(
      [
        { dayOfWeek: 'Tuesday', startsAt: '07:00:00', endsAt: '08:00:00' },
        { dayOfWeek: 'Monday', startsAt: '20:00:00', endsAt: '23:30:00' },
        { dayOfWeek: 'Monday', startsAt: '07:00:00', endsAt: '08:00:00' },
      ],
      true,
    )

    expect(groups).toEqual([
      {
        day: 'Segunda',
        times: [
          { index: 2, label: '07:00 às 08:00' },
          { index: 1, label: '20:00 às 23:30' },
        ],
      },
      { day: 'Terça', times: [{ index: 0, label: '07:00 às 08:00' }] },
    ])
  })

  it('lists what repeats before what happens on a date', () => {
    const groups = groupRoutineTimes(
      [
        { dayOfWeek: null, date: '2027-01-04', startsAt: null, endsAt: null },
        { dayOfWeek: 'Friday', date: null, startsAt: '14:00:00', endsAt: '16:00:00' },
      ],
      false,
    )

    expect(groups.map(({ day }) => day)).toEqual(['Toda sexta', '04/01/2027'])
    expect(groups[1]?.times).toEqual([{ index: 0, label: 'o dia todo' }])
  })
})
