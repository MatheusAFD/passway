import { PageError } from '@/common/components/page-error'
import { PageLoading } from '@/common/components/page-loading'
import { ExamNoticeRequired } from '@/modules/exam-notices/components/exam-notice-required'
import { RoutineEditor } from '@/modules/study-plan/components/routine-editor'
import { getTodayInSaoPaulo } from '@/modules/study-plan/utils/routine'
import { useStudyGoal } from '@/services/http/study-goal/use-study-goal-service'
import { useStudyRoutine } from '@/services/http/study-plan/use-study-plan-service'
import { createFileRoute } from '@tanstack/react-router'

export const Route = createFileRoute('/_authed/study-plan/routine')({ component: RoutinePage })

function RoutinePage() {
  const studyGoal = useStudyGoal()
  const routine = useStudyRoutine()

  if (studyGoal.isPending || routine.isPending) return <PageLoading />
  if (studyGoal.isError || routine.isError) return <PageError />
  if (!studyGoal.data) return <ExamNoticeRequired />

  return (
    <RoutineEditor studyGoal={studyGoal.data} routine={routine.data} today={getTodayInSaoPaulo()} />
  )
}
