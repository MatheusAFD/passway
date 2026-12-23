import '@/services/api-client'
import {
  ensureStudyWeekOptions,
  getPracticeProgressOptions,
  getStudyGoalsProgressOptions,
  getStudyNowOptions,
  listStudyGoalsOptions,
} from '@repo/api-types/react-query'
import { QueryClient, QueryObserver } from '@tanstack/react-query'
import { afterEach, describe, expect, it, vi } from 'vitest'
import { refreshStudyPlan } from './refresh-study-plan'

function watch(queryClient: QueryClient) {
  const requested: string[] = []
  const settleWeek: (() => void)[] = []
  const unsubscribes = [
    { name: 'week', queryKey: ensureStudyWeekOptions().queryKey },
    { name: 'now', queryKey: getStudyNowOptions().queryKey },
    { name: 'goals', queryKey: listStudyGoalsOptions().queryKey },
    { name: 'goalsProgress', queryKey: getStudyGoalsProgressOptions().queryKey },
    { name: 'practiceProgress', queryKey: getPracticeProgressOptions().queryKey },
  ].map(({ name, queryKey }) => {
    queryClient.setQueryData<unknown>(queryKey, name)
    return new QueryObserver<unknown>(queryClient, {
      queryKey,
      staleTime: Number.POSITIVE_INFINITY,
      queryFn: () => {
        requested.push(name)
        return name === 'week'
          ? new Promise((resolve) => settleWeek.push(() => resolve(name)))
          : name
      },
    }).subscribe(() => {})
  })

  return {
    requested,
    settleWeek: () => settleWeek[0]?.(),
    stop: () => {
      for (const unsubscribe of unsubscribes) unsubscribe()
    },
  }
}

describe('refreshStudyPlan', () => {
  afterEach(() => vi.restoreAllMocks())

  it('asks what to study only after the week is planned again', async () => {
    const queryClient = new QueryClient()
    const screen = watch(queryClient)

    const refreshed = refreshStudyPlan(queryClient)
    await vi.waitFor(() => expect(screen.requested).toContain('week'))

    expect(screen.requested).toEqual(['week'])

    screen.settleWeek()
    await refreshed

    expect([...screen.requested].sort()).toEqual([
      'goals',
      'goalsProgress',
      'now',
      'practiceProgress',
      'week',
    ])
    screen.stop()
  })
})
