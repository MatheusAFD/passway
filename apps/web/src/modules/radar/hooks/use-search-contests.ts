import { fetchWithoutTimeLimit } from '@/services/api-client'
import type { SearchContestsRequest } from '@repo/api-types'
import {
  getRadarOptions,
  getRadarQueryKey,
  searchContestsMutation,
} from '@repo/api-types/react-query'
import { useMutation, useQueryClient } from '@tanstack/react-query'
import { useEffect, useRef } from 'react'

export function useSearchContests() {
  const queryClient = useQueryClient()
  const controllerRef = useRef<AbortController>(null)

  useEffect(() => () => controllerRef.current?.abort(), [])

  const { mutate, ...search } = useMutation({
    ...searchContestsMutation({ fetch: fetchWithoutTimeLimit }),
    retry: false,
    onSuccess: async (radar, { body }) => {
      await queryClient.cancelQueries({ queryKey: getRadarQueryKey() })
      queryClient.setQueryData(getRadarOptions({ query: body }).queryKey, radar)
      queryClient.setQueryData(getRadarOptions({ query: {} }).queryKey, radar)
    },
  })

  return {
    ...search,
    searchContests: (body: SearchContestsRequest) => {
      const controller = new AbortController()
      controllerRef.current = controller
      mutate({ body, signal: controller.signal })
    },
  }
}
