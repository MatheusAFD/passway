import { formatDaysLeft, formatExamDate } from '@/modules/exam-notices/utils/format'
import { getTodayInSaoPaulo } from '@/modules/study-plan/utils/routine'
import type { ExamNoticeDetailResponse } from '@repo/api-types'
import {
  getStudyGoalImpactOptions,
  getStudyGoalsProgressOptions,
  listStudyGoalsOptions,
} from '@repo/api-types/react-query'
import { Button, buttonVariants } from '@repo/ui/components/button'
import { Card, CardContent } from '@repo/ui/components/card'
import { useQuery } from '@tanstack/react-query'
import { Link } from '@tanstack/react-router'
import { useRemoveStudyGoal } from '../hooks/use-remove-study-goal'
import { useSaveStudyGoal } from '../hooks/use-save-study-goal'
import { formatImpact, formatSharedTopics } from '../utils/format'
import { PriorityField } from './priority-field'

interface StudyGoalActionsProps {
  examNotice: ExamNoticeDetailResponse
}

export function StudyGoalActions({ examNotice: { slug, examDate } }: StudyGoalActionsProps) {
  const { data: studyGoals, isPending } = useQuery(listStudyGoalsOptions())
  const studyGoal = studyGoals?.find(({ examNoticeSlug }) => examNoticeSlug === slug)
  const hasOtherGoal = !!studyGoals?.some(({ examNoticeSlug }) => examNoticeSlug !== slug)
  const { data: impact } = useQuery({
    ...getStudyGoalImpactOptions({ path: { slug } }),
    enabled: hasOtherGoal && !studyGoal,
  })
  const { data: progress } = useQuery({
    ...getStudyGoalsProgressOptions(),
    enabled: hasOtherGoal && !!studyGoal,
  })
  const goalProgress = progress?.find(({ examNoticeSlug }) => examNoticeSlug === slug)
  const sharedTopics = goalProgress && formatSharedTopics(goalProgress)
  const saveStudyGoal = useSaveStudyGoal()
  const removeStudyGoal = useRemoveStudyGoal()
  const isSaving = saveStudyGoal.isPending || removeStudyGoal.isPending
  const error = saveStudyGoal.error ?? removeStudyGoal.error
  const chosenDate = studyGoal ? studyGoal.examDate : examDate

  return (
    <Card>
      <CardContent className="space-y-4 pt-5">
        <div className="flex flex-wrap items-center justify-between gap-x-6 gap-y-4">
          <div className="space-y-0.5">
            <p className="font-medium tabular-nums">{`Prova: ${formatExamDate(chosenDate)}`}</p>
            <p className="text-sm text-muted-foreground">
              {[
                chosenDate && formatDaysLeft(chosenDate, getTodayInSaoPaulo()),
                !studyGoal && impact && formatImpact(impact),
              ]
                .filter(Boolean)
                .join(' · ')}
            </p>
            {studyGoal && (
              <p className="text-sm text-muted-foreground">Você está estudando este edital</p>
            )}
            {studyGoal && sharedTopics && (
              <p className="text-sm text-muted-foreground">{sharedTopics}</p>
            )}
          </div>
          {studyGoal ? (
            <div className="flex flex-wrap items-center gap-2">
              <Link to="/study-plan/routine" className={buttonVariants({ variant: 'outline' })}>
                Mudar data
              </Link>
              <Button
                variant="ghost"
                disabled={isSaving}
                onClick={() => {
                  saveStudyGoal.reset()
                  removeStudyGoal.mutate({ path: { slug } })
                }}
              >
                Parar de estudar
              </Button>
            </div>
          ) : (
            <Button
              disabled={isPending || isSaving}
              onClick={() => {
                removeStudyGoal.reset()
                saveStudyGoal.mutate({
                  path: { slug },
                  body: { examDate: null, priority: 'Normal' },
                })
              }}
            >
              Estudar este edital
            </Button>
          )}
        </div>

        {studyGoal && hasOtherGoal && (
          <PriorityField
            value={studyGoal.priority}
            isDisabled={isSaving}
            onChange={(priority) =>
              saveStudyGoal.mutate({
                path: { slug },
                body: { examDate: studyGoal.hasOwnExamDate ? studyGoal.examDate : null, priority },
              })
            }
          />
        )}

        {error && (
          <p role="alert" className="text-sm text-destructive">
            {`Não deu para salvar sua escolha. ${error.detail ?? 'Tente de novo em instantes.'}`}
          </p>
        )}
      </CardContent>
    </Card>
  )
}
