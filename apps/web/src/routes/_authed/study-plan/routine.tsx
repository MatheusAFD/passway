import { PageError } from '@/common/components/page-error'
import { PageLoading } from '@/common/components/page-loading'
import { ExamNoticeRequired } from '@/modules/exam-notices/components/exam-notice-required'
import { RoutineEditor } from '@/modules/study-plan/components/routine-editor'
import { getTodayInSaoPaulo } from '@/modules/study-plan/utils/routine'
import { getStudyRoutineOptions, listStudyGoalsOptions } from '@repo/api-types/react-query'
import { useQuery } from '@tanstack/react-query'
import { createFileRoute } from '@tanstack/react-router'

export const Route = createFileRoute('/_authed/study-plan/routine')({ component: RoutinePage })

function RoutinePage() {
  const studyGoals = useQuery(listStudyGoalsOptions())
  const routine = useQuery(getStudyRoutineOptions())

  if (studyGoals.isPending || routine.isPending) return <PageLoading />
  if (studyGoals.isError || routine.isError) return <PageError />
  if (studyGoals.data.length === 0) return <ExamNoticeRequired />

  return (
    <RoutineEditor
      studyGoals={studyGoals.data}
      routine={routine.data}
      today={getTodayInSaoPaulo()}
    />
  )
}
