import {
  type ContestDecision,
  type RadarContestResponse,
  type RadarResponse,
  decideOnContest,
  forgetContestDecision,
} from '@repo/api-types'
import { getRadarQueryKey } from '@repo/api-types/react-query'
import { useMutation, useQueryClient } from '@tanstack/react-query'
import { useState } from 'react'
import { setDecision } from '../utils/contests'

type DecideOnContestParams = {
  contest: RadarContestResponse
  decision: ContestDecision | null
}

const mutationKey = ['decide-on-contest']

export function useDecideOnContest() {
  const queryClient = useQueryClient()
  const [failedIds, setFailedIds] = useState<string[]>([])

  function showDecision(id: string, decision: ContestDecision | null) {
    queryClient.setQueriesData<RadarResponse>(
      { queryKey: getRadarQueryKey() },
      (radar) => radar && setDecision(radar, id, decision),
    )
  }

  const { mutate: decide } = useMutation({
    mutationKey,
    scope: { id: 'decide-on-contest' },
    mutationFn: async ({ contest: { id }, decision }: DecideOnContestParams) => {
      if (decision) {
        await decideOnContest({ path: { id }, body: { decision }, throwOnError: true })
      } else {
        await forgetContestDecision({ path: { id }, throwOnError: true })
      }
    },
    onMutate: async ({ contest: { id }, decision }) => {
      setFailedIds((ids) => ids.filter((failedId) => failedId !== id))
      await queryClient.cancelQueries({ queryKey: getRadarQueryKey() })
      showDecision(id, decision)
    },
    onError: (_error, { contest }) => {
      showDecision(contest.id, contest.decision)
      setFailedIds((ids) => [...ids, contest.id])
    },
    onSettled: () => {
      if (queryClient.isMutating({ mutationKey }) > 1) return
      return queryClient.invalidateQueries({ queryKey: getRadarQueryKey() })
    },
  })

  return { decide, failedIds }
}
