import { PageHeader } from '@/common/components/page-header'
import { useSaveStudyGoal } from '@/modules/study-goal/hooks/use-save-study-goal'
import { zodResolver } from '@hookform/resolvers/zod'
import type { StudyGoalResponse, StudyRoutineResponse } from '@repo/api-types'
import { Button } from '@repo/ui/components/button'
import { Card, CardContent, CardDescription, CardHeader } from '@repo/ui/components/card'
import { useNavigate } from '@tanstack/react-router'
import { useFieldArray, useForm } from 'react-hook-form'
import { useSetStudyRoutine } from '../hooks/use-set-study-routine'
import { type RoutineForm, createRoutineSchema } from '../schemas/study-plan.schema'
import { formatDuration, formatRestrictionDay, formatTimeRange } from '../utils/format'
import { countWeeklyMinutes } from '../utils/routine'
import { weekDays } from '../utils/week-days'
import { AvailabilityForm } from './availability-form'
import { ExamDateField } from './exam-date-field'
import { FieldError } from './field-error'
import { RestrictionForm } from './restriction-form'
import { RoutineEntry } from './routine-entry'

interface RoutineEditorProps {
  studyGoals: StudyGoalResponse[]
  routine: StudyRoutineResponse
  today: string
}

export function RoutineEditor({ studyGoals, routine, today }: RoutineEditorProps) {
  const navigate = useNavigate()
  const saveStudyGoal = useSaveStudyGoal()
  const setStudyRoutine = useSetStudyRoutine()

  const {
    control,
    register,
    handleSubmit,
    watch,
    clearErrors,
    formState: { errors, isSubmitting },
  } = useForm<RoutineForm>({
    resolver: zodResolver(createRoutineSchema(today)),
    defaultValues: {
      ...routine,
      exams: studyGoals.map(({ examNoticeSlug, examDate, hasExamPassed }) => ({
        slug: examNoticeSlug,
        examDate: hasExamPassed ? '' : (examDate ?? ''),
      })),
    },
  })
  const availability = useFieldArray({ control, name: 'availability' })
  const restrictions = useFieldArray({ control, name: 'restrictions' })
  const weeklyMinutes = countWeeklyMinutes({
    availability: watch('availability'),
    restrictions: watch('restrictions'),
  })
  const saveError = saveStudyGoal.error ?? setStudyRoutine.error

  async function onSubmit({ exams, ...data }: RoutineForm) {
    try {
      for (const { slug, examDate } of exams) {
        const studyGoal = studyGoals.find(({ examNoticeSlug }) => examNoticeSlug === slug)
        if (!studyGoal || studyGoal.examDate === examDate) continue
        await saveStudyGoal.mutateAsync({
          path: { slug },
          body: { examDate, priority: studyGoal.priority },
        })
      }
      await setStudyRoutine.mutateAsync({ body: data })
    } catch {
      return
    }
    await navigate({ to: '/study-plan' })
  }

  return (
    <div className="max-w-3xl space-y-6">
      <PageHeader
        title="Sua rotina"
        description="Conte como é sua semana. O plano se encaixa nela, e dá para mudar quando quiser."
      />

      <section aria-labelledby="availability-heading">
        <Card>
          <CardHeader>
            <h2 id="availability-heading" className="font-semibold">
              Quando você consegue estudar?
            </h2>
            <CardDescription>Vale para toda semana.</CardDescription>
          </CardHeader>
          <CardContent className="space-y-6">
            {availability.fields.length > 0 && (
              <ul className="grid gap-x-10 sm:grid-cols-2">
                {availability.fields.map((time, index) => (
                  <RoutineEntry
                    key={time.id}
                    day={weekDays[time.dayOfWeek].name}
                    time={formatTimeRange(time.startsAt, time.endsAt)}
                    onRemove={() => availability.remove(index)}
                  />
                ))}
              </ul>
            )}
            <AvailabilityForm
              availability={watch('availability')}
              onAdd={(times) => {
                availability.append(times, { shouldFocus: false })
                clearErrors('availability')
              }}
            />
          </CardContent>
        </Card>
      </section>

      <section aria-labelledby="restrictions-heading">
        <Card>
          <CardHeader>
            <h2 id="restrictions-heading" className="font-semibold">
              O que atrapalha?
            </h2>
            <CardDescription>
              Compromissos dentro dos seus horários livres. O plano desvia deles.
            </CardDescription>
          </CardHeader>
          <CardContent className="space-y-6">
            {restrictions.fields.length > 0 && (
              <ul className="grid gap-x-10 sm:grid-cols-2">
                {restrictions.fields.map((restriction, index) => (
                  <RoutineEntry
                    key={restriction.id}
                    day={formatRestrictionDay(restriction)}
                    time={formatTimeRange(restriction.startsAt, restriction.endsAt)}
                    onRemove={() => restrictions.remove(index)}
                  />
                ))}
              </ul>
            )}
            <RestrictionForm
              today={today}
              onAdd={(added) => restrictions.append(added, { shouldFocus: false })}
            />
          </CardContent>
        </Card>
      </section>

      <form onSubmit={handleSubmit(onSubmit)} className="space-y-4" noValidate>
        <Card>
          <CardContent className="divide-y pt-1 pb-1">
            {studyGoals.map(({ examNoticeSlug, examNoticeName, hasExamPassed }, index) => (
              <ExamDateField
                key={examNoticeSlug}
                examNoticeName={studyGoals.length > 1 ? examNoticeName : undefined}
                hasExamPassed={hasExamPassed}
                today={today}
                input={register(`exams.${index}.examDate`)}
                error={errors.exams?.[index]?.examDate?.message}
              />
            ))}
          </CardContent>
        </Card>

        {availability.fields.length > 0 && (
          <output className="block text-sm">
            {weeklyMinutes > 0
              ? `Isso dá ${formatDuration(weeklyMinutes)} por semana.`
              : 'Com essas restrições não sobra horário livre na semana.'}
          </output>
        )}
        <FieldError id="availability-error" message={errors.availability?.message} />
        {saveError && !isSubmitting && (
          <p role="alert" className="text-sm text-destructive">
            Não deu para salvar sua rotina. {saveError.detail}
          </p>
        )}

        <Button type="submit" disabled={isSubmitting}>
          {isSubmitting ? 'Montando…' : 'Montar minha semana'}
        </Button>
      </form>
    </div>
  )
}
