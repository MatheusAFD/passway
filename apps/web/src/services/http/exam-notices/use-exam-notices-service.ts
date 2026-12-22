import { useQuery } from '@tanstack/react-query'
import { examNoticesService } from '.'

export const examNoticesQueryKey = 'exam-notices' as const

export function useExamNotices() {
  return useQuery({
    queryKey: [examNoticesQueryKey],
    queryFn: async () => {
      const [error, result] = await examNoticesService.list()
      if (error || !result) throw error || new Error('Failed to fetch exam notices')
      return result
    },
  })
}

export function useExamNotice(slug: string) {
  return useQuery({
    queryKey: [examNoticesQueryKey, slug],
    queryFn: async () => {
      const [error, result] = await examNoticesService.get(slug)
      if (error || !result) throw error || new Error('Failed to fetch exam notice')
      return result
    },
  })
}
