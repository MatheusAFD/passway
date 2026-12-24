import { fetchWithoutTimeLimit } from '@/services/api-client'
import type { AnalyzeExamNoticeRequest } from '@repo/api-types'
import { analyzeExamNoticeMutation, getExamNoticeDraftOptions } from '@repo/api-types/react-query'
import { useMutation, useQueryClient } from '@tanstack/react-query'
import { useLeaveSignal } from './use-leave-signal'

export function useAnalyzeExamNotice() {
  const queryClient = useQueryClient()
  const getSignal = useLeaveSignal()
  const { mutate, ...analysis } = useMutation({
    ...analyzeExamNoticeMutation({ fetch: fetchWithoutTimeLimit }),
    retry: false,
    onSuccess: (draft) => queryClient.setQueryData(getExamNoticeDraftOptions().queryKey, draft),
  })

  return {
    ...analysis,
    analyzeExamNotice: (body: AnalyzeExamNoticeRequest, onSuccess: () => void) =>
      mutate({ body, signal: getSignal() }, { onSuccess }),
  }
}
