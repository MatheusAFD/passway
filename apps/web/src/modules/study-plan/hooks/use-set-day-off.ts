import { cancelDayOff, takeDayOff } from '@repo/api-types'
import { getStudyRoutineQueryKey } from '@repo/api-types/react-query'
import { useMutation, useQueryClient } from '@tanstack/react-query'
import { refreshStudyPlan } from '../utils/refresh-study-plan'

interface SetDayOffParams {
  date: string
  isDayOff: boolean
}

export function useSetDayOff() {
  const queryClient = useQueryClient()

  return useMutation({
    mutationFn: ({ date, isDayOff }: SetDayOffParams) => {
      const setDayOff = isDayOff ? takeDayOff : cancelDayOff
      return setDayOff({ path: { date }, throwOnError: true })
    },
    onSuccess: () => queryClient.resetQueries({ queryKey: getStudyRoutineQueryKey() }),
    onSettled: () => refreshStudyPlan(queryClient),
  })
}
