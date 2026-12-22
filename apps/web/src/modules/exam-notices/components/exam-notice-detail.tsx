import { useSetStudyGoal } from '@/modules/study-goal/hooks/use-set-study-goal'
import type { ExamNoticeDetailResponse } from '@repo/api-types'
import { getStudyGoalOptions } from '@repo/api-types/react-query'
import { Button } from '@repo/ui/components/button'
import { useQuery } from '@tanstack/react-query'
import { formatExamDate } from '../utils/format'
import { SubjectSection } from './subject-section'

interface ExamNoticeDetailProps {
  examNotice: ExamNoticeDetailResponse
}

export function ExamNoticeDetail({ examNotice }: ExamNoticeDetailProps) {
  const studyGoal = useQuery(getStudyGoalOptions())
  const setStudyGoal = useSetStudyGoal()
  const isChosen = studyGoal.data?.examNoticeSlug === examNotice.slug

  return (
    <div className="space-y-6">
      <header className="flex flex-col gap-4 sm:flex-row sm:items-start sm:justify-between">
        <div className="space-y-1">
          <h1 className="text-2xl font-semibold">{examNotice.name}</h1>
          <p className="text-sm text-muted-foreground">
            {examNotice.organization} · {examNotice.board} · {examNotice.year}
          </p>
          <p className="text-sm">Prova: {formatExamDate(examNotice.examDate)}</p>
        </div>
        {isChosen ? (
          <p className="text-sm font-medium">Você está estudando este edital</p>
        ) : (
          <Button
            disabled={studyGoal.isPending || setStudyGoal.isPending}
            onClick={() => setStudyGoal.mutate({ body: { examNoticeSlug: examNotice.slug } })}
          >
            Estudar este edital
          </Button>
        )}
      </header>

      {setStudyGoal.isError && (
        <p role="alert" className="text-sm text-destructive">
          Não deu para salvar sua escolha. Tente de novo em instantes.
        </p>
      )}

      {examNotice.subjects.map((subject) => (
        <SubjectSection key={subject.name} subject={subject} />
      ))}
    </div>
  )
}
