import { PageError } from '@/common/components/page-error'
import { PageHeader } from '@/common/components/page-header'
import { PageLoading } from '@/common/components/page-loading'
import { ExamNoticeRequired } from '@/modules/exam-notices/components/exam-notice-required'
import { OpenMockExam } from '@/modules/mock-exam/components/open-mock-exam'
import { AccuracyCard } from '@/modules/practice/components/accuracy-card'
import { StudyGoalsCard } from '@/modules/study-goal/components/study-goals-card'
import { NextSessions } from '@/modules/study-plan/components/next-sessions'
import { formatFullDate } from '@/modules/study-plan/utils/format'
import { getTodayInSaoPaulo } from '@/modules/study-plan/utils/routine'
import { ExtraStudy } from '@/modules/study-session/components/extra-study'
import {
  getMockExamOverviewOptions,
  getPracticeProgressOptions,
  listStudyGoalsOptions,
} from '@repo/api-types/react-query'
import { useQuery } from '@tanstack/react-query'
import { createFileRoute } from '@tanstack/react-router'

export const Route = createFileRoute('/_authed/dashboard')({ component: DashboardPage })

function DashboardPage() {
  const { data: studyGoals, isPending, isError } = useQuery(listStudyGoalsOptions())
  const hasStudyGoal = !!studyGoals?.length
  const { data: progress } = useQuery({ ...getPracticeProgressOptions(), enabled: hasStudyGoal })
  const { data: mockExams } = useQuery({ ...getMockExamOverviewOptions(), enabled: hasStudyGoal })
  const today = getTodayInSaoPaulo()

  if (isPending) return <PageLoading />
  if (isError) return <PageError />
  if (!hasStudyGoal) return <ExamNoticeRequired />

  return (
    <div className="space-y-6">
      <PageHeader title="Hoje" description={formatFullDate(today)} />
      <div className="grid items-start gap-5 lg:grid-cols-[minmax(0,1fr)_300px]">
        <div className="space-y-5">
          {mockExams?.open && <OpenMockExam mockExam={mockExams.open} />}
          <NextSessions />
          <ExtraStudy />
        </div>
        <div className="space-y-5">
          <StudyGoalsCard studyGoals={studyGoals} today={today} />
          {progress && <AccuracyCard progress={progress} />}
        </div>
      </div>
    </div>
  )
}
