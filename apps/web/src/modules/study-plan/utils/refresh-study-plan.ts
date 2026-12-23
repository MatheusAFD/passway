import {
  ensureStudyWeekQueryKey,
  getPracticeProgressQueryKey,
  getStudyGoalsProgressQueryKey,
  getStudyNowQueryKey,
  listStudyGoalsQueryKey,
} from '@repo/api-types/react-query'
import type { QueryClient } from '@tanstack/react-query'

export async function refreshStudyPlan(queryClient: QueryClient) {
  await queryClient.invalidateQueries({ queryKey: ensureStudyWeekQueryKey() })
  await Promise.all([
    queryClient.invalidateQueries({ queryKey: getStudyNowQueryKey() }),
    queryClient.invalidateQueries({ queryKey: listStudyGoalsQueryKey() }),
    queryClient.invalidateQueries({ queryKey: getStudyGoalsProgressQueryKey() }),
    queryClient.invalidateQueries({ queryKey: getPracticeProgressQueryKey() }),
  ])
}
