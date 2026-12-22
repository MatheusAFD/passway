import { PageError } from '@/common/components/page-error'
import { PageLoading } from '@/common/components/page-loading'
import { formatExamDate } from '@/modules/exam-notices/utils/format'
import { useStudyGoal } from '@/services/http/study-goal/use-study-goal-service'
import { buttonVariants } from '@repo/ui/components/button'
import { Card, CardContent, CardDescription, CardHeader } from '@repo/ui/components/card'
import { Link, createFileRoute } from '@tanstack/react-router'

export const Route = createFileRoute('/_authed/dashboard')({ component: DashboardPage })

function DashboardPage() {
  const { data: studyGoal, isPending, isError } = useStudyGoal()

  if (isPending) return <PageLoading />
  if (isError) return <PageError />

  if (!studyGoal) {
    return (
      <div className="flex flex-col items-center gap-4 py-24 text-center">
        <h1 className="text-2xl font-semibold">Qual prova você quer fazer?</h1>
        <p className="max-w-md text-muted-foreground">
          Escolha um edital para começar. Dá para trocar quando quiser.
        </p>
        <Link to="/exam-notices" className={buttonVariants()}>
          Ver editais
        </Link>
      </div>
    )
  }

  return (
    <Card>
      <CardHeader>
        <CardDescription>Você está estudando para</CardDescription>
        <h1 className="text-2xl font-semibold">{studyGoal.examNoticeName}</h1>
      </CardHeader>
      <CardContent className="space-y-4">
        <p>Prova: {formatExamDate(studyGoal.examDate)}</p>
        <div className="flex flex-wrap gap-2">
          <Link
            to="/exam-notices/$slug"
            params={{ slug: studyGoal.examNoticeSlug }}
            className={buttonVariants()}
          >
            Ver matérias
          </Link>
          <Link to="/exam-notices" className={buttonVariants({ variant: 'outline' })}>
            Trocar de edital
          </Link>
        </div>
      </CardContent>
    </Card>
  )
}
