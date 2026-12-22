import { PageError } from '@/common/components/page-error'
import { PageLoading } from '@/common/components/page-loading'
import { ExamNoticeRequired } from '@/modules/exam-notices/components/exam-notice-required'
import { RoutineEditor } from '@/modules/study-plan/components/routine-editor'
import { getTodayInSaoPaulo } from '@/modules/study-plan/utils/routine'
import { useStudyRoutine } from '@/services/http/study-plan/use-study-plan-service'
import { getStudyGoalOptions } from '@repo/api-types/react-query'
import { useQuery } from '@tanstack/react-query'
import { createFileRoute } from '@tanstack/react-router'

export const Route = createFileRoute('/_authed/study-plan/routine')({ component: RoutinePage })

function RoutinePage() {
  const studyGoal = useQuery(getStudyGoalOptions())
  const routine = useStudyRoutine()

  if (studyGoal.isPending || routine.isPending) return <PageLoading />
  if (studyGoal.isError || routine.isError) return <PageError />
  if (!studyGoal.data) return <ExamNoticeRequired />

  return (
    <RoutineEditor studyGoal={studyGoal.data} routine={routine.data} today={getTodayInSaoPaulo()} />
  )
}
