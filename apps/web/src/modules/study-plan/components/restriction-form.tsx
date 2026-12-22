import { zodResolver } from '@hookform/resolvers/zod'
import type { TimeRestrictionRequest } from '@repo/api-types'
import { Button } from '@repo/ui/components/button'
import { Checkbox } from '@repo/ui/components/checkbox'
import { Input } from '@repo/ui/components/input'
import { Label } from '@repo/ui/components/label'
import {
  Select,
  SelectContent,
  SelectItem,
  SelectTrigger,
  SelectValue,
} from '@repo/ui/components/select'
import { useId } from 'react'
import { Controller, useForm } from 'react-hook-form'
import { type RestrictionForm as FormValues, restrictionSchema } from '../schemas/study-plan.schema'
import { FieldError } from './field-error'
import { TimeFields } from './time-fields'
import { WeekDaysField } from './week-days-field'

interface RestrictionFormProps {
  today: string
  onAdd: (restrictions: TimeRestrictionRequest[]) => void
}

const emptyForm: FormValues = {
  repeat: 'Weekly',
  days: [],
  date: '',
  isAllDay: false,
  startsAt: '',
  endsAt: '',
}

export function RestrictionForm({ today, onAdd }: RestrictionFormProps) {
  const id = useId()
  const {
    control,
    register,
    handleSubmit,
    reset,
    watch,
    formState: { errors },
  } = useForm<FormValues>({
    resolver: zodResolver(restrictionSchema),
    defaultValues: emptyForm,
  })
  const repeat = watch('repeat')
  const isAllDay = watch('isAllDay')

  function onSubmit(values: FormValues) {
    const time = values.isAllDay
      ? { startsAt: null, endsAt: null }
      : { startsAt: `${values.startsAt}:00`, endsAt: `${values.endsAt}:00` }
    onAdd(
      values.repeat === 'Once'
        ? [{ dayOfWeek: null, date: values.date, ...time }]
        : values.days.map((dayOfWeek) => ({ dayOfWeek, date: null, ...time })),
    )
    // Without values, it would fire the browser's reset event, which makes the checkboxes validate again.
    reset(emptyForm)
  }

  return (
    <form onSubmit={handleSubmit(onSubmit)} className="space-y-4" noValidate>
      <div className="space-y-1">
        <Label htmlFor={`${id}-repeat`}>Quando acontece</Label>
        <Controller
          control={control}
          name="repeat"
          render={({ field }) => (
            <Select value={field.value} onValueChange={field.onChange}>
              <SelectTrigger id={`${id}-repeat`} className="w-48">
                <SelectValue />
              </SelectTrigger>
              <SelectContent>
                <SelectItem value="Weekly">Toda semana</SelectItem>
                <SelectItem value="Once">Em uma data</SelectItem>
              </SelectContent>
            </Select>
          )}
        />
      </div>

      {repeat === 'Weekly' ? (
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
      ) : (
        <div className="space-y-1">
          <Label htmlFor={`${id}-date`}>Data</Label>
          <Input
            id={`${id}-date`}
            type="date"
            min={today}
            className="w-44"
            aria-invalid={!!errors.date}
            aria-describedby={errors.date && `${id}-date-error`}
            {...register('date')}
          />
          <FieldError id={`${id}-date-error`} message={errors.date?.message} />
        </div>
      )}

      <div className="flex items-center gap-2">
        <Controller
          control={control}
          name="isAllDay"
          render={({ field }) => (
            <Checkbox
              id={`${id}-all-day`}
              checked={field.value}
              onCheckedChange={(checked) => field.onChange(checked === true)}
            />
          )}
        />
        <Label htmlFor={`${id}-all-day`}>O dia todo</Label>
      </div>

      {!isAllDay && (
        <TimeFields
          startsAt={register('startsAt')}
          endsAt={register('endsAt')}
          startsAtError={errors.startsAt?.message}
          endsAtError={errors.endsAt?.message}
        />
      )}

      <Button type="submit" variant="outline">
        Adicionar restrição
      </Button>
    </form>
  )
}
