import { PageError } from '@/common/components/page-error'
import { PageHeader } from '@/common/components/page-header'
import { PageLoading } from '@/common/components/page-loading'
import { ExamNoticeRow } from '@/modules/exam-notices/components/exam-notice-row'
import { listExamNoticesOptions, listStudyGoalsOptions } from '@repo/api-types/react-query'
import { buttonVariants } from '@repo/ui/components/button'
import { Card } from '@repo/ui/components/card'
import { Plus, Radar } from '@repo/ui/components/icons'
import { useQuery } from '@tanstack/react-query'
import { Link, createFileRoute } from '@tanstack/react-router'

export const Route = createFileRoute('/_authed/exam-notices/')({ component: ExamNoticesPage })

function ExamNoticesPage() {
  const { data: examNotices, isPending, isError } = useQuery(listExamNoticesOptions())
  const studyGoals = useQuery(listStudyGoalsOptions())

  if (isPending || studyGoals.isPending) return <PageLoading />
  if (isError || studyGoals.isError) return <PageError />

  const studiedSlugs = new Set(studyGoals.data.map(({ examNoticeSlug }) => examNoticeSlug))
  const studiedFirst = [...examNotices].sort(
    (one, other) => Number(studiedSlugs.has(other.slug)) - Number(studiedSlugs.has(one.slug)),
  )

  return (
    <div className="space-y-6">
      <PageHeader
        title="Editais"
        description="Dá para estudar para mais de um: o que cai nos dois conta para os dois."
      >
        <Link to="/radar" className={buttonVariants({ variant: 'outline' })}>
          <Radar aria-hidden="true" className="size-4" />
          Ver o Radar
        </Link>
        <Link to="/exam-notices/new" className={buttonVariants()}>
          <Plus aria-hidden="true" className="size-4" />
          Adicionar edital
        </Link>
      </PageHeader>
      {examNotices.length === 0 ? (
        <p className="text-muted-foreground">Ainda não há editais por aqui.</p>
      ) : (
        <Card className="overflow-hidden">
          <ul className="divide-y">
            {studiedFirst.map((examNotice) => (
              <ExamNoticeRow
                key={examNotice.slug}
                examNotice={examNotice}
                isStudied={studiedSlugs.has(examNotice.slug)}
              />
            ))}
          </ul>
        </Card>
      )}
    </div>
  )
}
