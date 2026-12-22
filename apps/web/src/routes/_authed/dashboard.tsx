import { PageError } from '@/common/components/page-error'
import { PageLoading } from '@/common/components/page-loading'
import { ExamNoticeRequired } from '@/modules/exam-notices/components/exam-notice-required'
import { formatExamDate } from '@/modules/exam-notices/utils/format'
import { formatTimeLeft } from '@/modules/mock-exam/utils/format'
import { formatAccuracy } from '@/modules/practice/utils/format'
import { NextSessions } from '@/modules/study-plan/components/next-sessions'
import { useMockExamOptions } from '@/services/http/mock-exam/use-mock-exam-service'
import { usePracticeProgress } from '@/services/http/practice/use-practice-service'
import { useStudyGoal } from '@/services/http/study-goal/use-study-goal-service'
import type { OpenMockExamResponse } from '@repo/api-types'
import { buttonVariants } from '@repo/ui/components/button'
import { Card, CardContent, CardDescription, CardHeader } from '@repo/ui/components/card'
import { Link, createFileRoute } from '@tanstack/react-router'

export const Route = createFileRoute('/_authed/dashboard')({ component: DashboardPage })

function DashboardPage() {
  const { data: studyGoal, isPending, isError } = useStudyGoal()
  const { data: progress } = usePracticeProgress({ enabled: !!studyGoal })
  const { data: mockExams } = useMockExamOptions({ enabled: !!studyGoal })

  if (isPending) return <PageLoading />
  if (isError) return <PageError />

  if (!studyGoal) return <ExamNoticeRequired />

  return (
    <div className="space-y-6">
      <Card>
        <CardHeader>
          <CardDescription>Você está estudando para</CardDescription>
          <h1 className="text-2xl font-semibold">{studyGoal.examNoticeName}</h1>
        </CardHeader>
        <CardContent className="space-y-4">
          <p>Prova: {formatExamDate(studyGoal.examDate)}</p>
          {progress && <p>Suas respostas: {formatAccuracy(progress)}</p>}
          <div className="flex flex-wrap gap-2">
            <Link to="/practice" className={buttonVariants()}>
              Praticar
            </Link>
            <Link to="/mock-exams" className={buttonVariants({ variant: 'outline' })}>
              {mockExams?.open
                ? `Simulado aberto: ${describeOpen(mockExams.open)}`
                : 'Fazer simulado'}
            </Link>
            <Link
              to="/exam-notices/$slug"
              params={{ slug: studyGoal.examNoticeSlug }}
              className={buttonVariants({ variant: 'outline' })}
            >
              Ver matérias
            </Link>
            <Link to="/exam-notices" className={buttonVariants({ variant: 'outline' })}>
              Trocar de edital
            </Link>
          </div>
        </CardContent>
      </Card>
      <NextSessions />
    </div>
  )
}

function describeOpen({ secondsLeft }: OpenMockExamResponse): string {
  return secondsLeft === 0 ? 'ver resultado' : `faltam ${formatTimeLeft(secondsLeft)}`
}
