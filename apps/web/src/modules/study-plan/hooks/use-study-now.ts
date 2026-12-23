import { ensureStudyWeekOptions, getStudyNowOptions } from '@repo/api-types/react-query'
import { useQuery } from '@tanstack/react-query'

export function useStudyNow() {
  const { isFetching: isPlanningWeek } = useQuery(ensureStudyWeekOptions())

  return useQuery({ ...getStudyNowOptions(), enabled: !isPlanningWeek })
}
