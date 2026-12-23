import { cancelDayOff, takeDayOff } from '@repo/api-types'
import { useMutation, useQueryClient } from '@tanstack/react-query'
import { refreshStudyPlan } from '../utils/refresh-study-plan'

type SetDayOffParams = {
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
    onSettled: () => refreshStudyPlan(queryClient),
  })
}
