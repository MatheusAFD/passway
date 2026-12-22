import { zodResolver } from '@hookform/resolvers/zod'
import type { AvailableTimeRequest } from '@repo/api-types'
import { Button } from '@repo/ui/components/button'
import { Controller, useForm } from 'react-hook-form'
import {
  type AvailabilityForm as FormValues,
  availabilitySchema,
} from '../schemas/study-plan.schema'
import { hasOverlap } from '../utils/routine'
import { TimeFields } from './time-fields'
import { WeekDaysField } from './week-days-field'

interface AvailabilityFormProps {
  availability: AvailableTimeRequest[]
  onAdd: (times: AvailableTimeRequest[]) => void
}

const emptyForm: FormValues = { days: [], startsAt: '', endsAt: '' }

export function AvailabilityForm({ availability, onAdd }: AvailabilityFormProps) {
  const {
    control,
    register,
    handleSubmit,
    reset,
    setError,
    formState: { errors },
  } = useForm<FormValues>({
    resolver: zodResolver(availabilitySchema),
    defaultValues: emptyForm,
  })

  function onSubmit({ days, startsAt, endsAt }: FormValues) {
    const times = days.map((dayOfWeek) => ({
      dayOfWeek,
      startsAt: `${startsAt}:00`,
      endsAt: `${endsAt}:00`,
    }))
    if (hasOverlap([...availability, ...times])) {
      setError('endsAt', { message: 'Esse horário cruza com outro que você já marcou' })
      return
    }

    onAdd(times)
    // Without values, it would fire the browser's reset event, which makes the checkboxes validate again.
    reset(emptyForm)
  }

  return (
    <form onSubmit={handleSubmit(onSubmit)} className="space-y-4" noValidate>
      <Controller
        control={control}
        name="days"
        render={({ field }) => (
          <WeekDaysField
            value={field.value}
            error={errors.days?.message}
            onChange={field.onChange}
          />
        )}
      />
      <TimeFields
        startsAt={register('startsAt')}
        endsAt={register('endsAt')}
        startsAtError={errors.startsAt?.message}
        endsAtError={errors.endsAt?.message}
      />
      <Button type="submit" variant="outline">
        Adicionar horário
      </Button>
    </form>
  )
}
