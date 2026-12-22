import { useSetStudyGoal } from '@/modules/study-goal/hooks/use-set-study-goal'
import { useSetStudyRoutine } from '@/services/http/study-plan/use-study-plan-service'
import { zodResolver } from '@hookform/resolvers/zod'
import type { StudyGoalResponse, StudyRoutineResponse } from '@repo/api-types'
import { Button } from '@repo/ui/components/button'
import { Card, CardContent, CardDescription, CardHeader } from '@repo/ui/components/card'
import { Input } from '@repo/ui/components/input'
import { Label } from '@repo/ui/components/label'
import { useNavigate } from '@tanstack/react-router'
import { useFieldArray, useForm } from 'react-hook-form'
import { type RoutineForm, createRoutineSchema } from '../schemas/study-plan.schema'
import { formatDuration, formatRestrictionDay, formatTimeRange } from '../utils/format'
import { countWeeklyMinutes } from '../utils/routine'
import { getWeekDay } from '../utils/week-days'
import { AvailabilityForm } from './availability-form'
import { FieldError } from './field-error'
import { RestrictionForm } from './restriction-form'
import { RoutineEntry } from './routine-entry'

interface RoutineEditorProps {
  studyGoal: StudyGoalResponse
  routine: StudyRoutineResponse
  today: string
}

export function RoutineEditor({ studyGoal, routine, today }: RoutineEditorProps) {
  const navigate = useNavigate()
  const setStudyGoal = useSetStudyGoal()
  const setStudyRoutine = useSetStudyRoutine()
  const hasExamPassed = !!studyGoal.examDate && studyGoal.examDate < today

  const {
    control,
    register,
    handleSubmit,
    watch,
    clearErrors,
    formState: { errors, isSubmitting },
  } = useForm<RoutineForm>({
    resolver: zodResolver(createRoutineSchema(today)),
    defaultValues: { ...routine, examDate: hasExamPassed ? '' : (studyGoal.examDate ?? '') },
  })
  const availability = useFieldArray({ control, name: 'availability' })
  const restrictions = useFieldArray({ control, name: 'restrictions' })
  const weeklyMinutes = countWeeklyMinutes({
    availability: watch('availability'),
    restrictions: watch('restrictions'),
  })
  const saveError = setStudyGoal.error ?? setStudyRoutine.error

  async function onSubmit({ examDate, ...data }: RoutineForm) {
    try {
      if (examDate !== studyGoal.examDate) {
        await setStudyGoal.mutateAsync({
          body: { examNoticeSlug: studyGoal.examNoticeSlug, examDate },
        })
      }
      await setStudyRoutine.mutateAsync(data)
    } catch {
      // The failed mutation keeps the error, shown next to the button.
      return
    }
    await navigate({ to: '/study-plan' })
  }

  return (
    <div className="space-y-6">
      <header className="space-y-1">
        <h1 className="text-2xl font-semibold">Sua rotina</h1>
        <p className="text-sm text-muted-foreground">
          Conte como é sua semana. O plano se encaixa nela, e dá para mudar quando quiser.
        </p>
      </header>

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
              <ul className="divide-y">
                {availability.fields.map((time, index) => (
                  <RoutineEntry
                    key={time.id}
                    day={getWeekDay(time.dayOfWeek).name}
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
              <ul className="divide-y">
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
        <div className="space-y-1">
          <Label htmlFor="exam-date">Data da prova</Label>
          {hasExamPassed && (
            <p className="text-sm text-muted-foreground">
              A prova deste edital já passou. Escolha uma data para mirar.
            </p>
          )}
          <Input
            id="exam-date"
            type="date"
            min={today}
            className="w-44"
            aria-invalid={!!errors.examDate}
            aria-describedby={errors.examDate && 'exam-date-error'}
            {...register('examDate')}
          />
          <FieldError id="exam-date-error" message={errors.examDate?.message} />
        </div>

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
            Não deu para salvar sua rotina. {saveError.message}
          </p>
        )}

        <Button type="submit" disabled={isSubmitting}>
          {isSubmitting ? 'Montando…' : 'Montar minha semana'}
        </Button>
      </form>
    </div>
  )
}
