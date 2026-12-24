import { fetchWithoutTimeLimit } from '@/services/api-client'
import { getExamNoticeDraftOptions, uploadExamNoticeMutation } from '@repo/api-types/react-query'
import { useMutation, useQueryClient } from '@tanstack/react-query'
import { useLeaveSignal } from './use-leave-signal'

export function useUploadExamNotice() {
  const queryClient = useQueryClient()
  const getSignal = useLeaveSignal()
  const { mutate, ...upload } = useMutation({
    ...uploadExamNoticeMutation({ fetch: fetchWithoutTimeLimit }),
    retry: false,
    onSuccess: (draft) => queryClient.setQueryData(getExamNoticeDraftOptions().queryKey, draft),
  })

  return {
    ...upload,
    uploadExamNotice: (file: File, onSuccess: () => void) =>
      mutate({ body: file, bodySerializer: null, signal: getSignal() }, { onSuccess }),
  }
}
