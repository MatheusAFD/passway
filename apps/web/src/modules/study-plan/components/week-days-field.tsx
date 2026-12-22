import type { DayOfWeek } from '@repo/api-types'
import { Checkbox } from '@repo/ui/components/checkbox'
import { Label } from '@repo/ui/components/label'
import { useId } from 'react'
import { daysOfWeek, weekDays } from '../utils/week-days'
import { FieldError } from './field-error'

interface WeekDaysFieldProps {
  value: DayOfWeek[]
  error?: string
  onChange: (days: DayOfWeek[]) => void
}

export function WeekDaysField({ value, error, onChange }: WeekDaysFieldProps) {
  const id = useId()

  return (
    <fieldset className="space-y-2" aria-describedby={error && `${id}-error`}>
      <legend className="text-sm font-medium">Dias</legend>
      <div className="flex flex-wrap gap-x-4 gap-y-2">
        {daysOfWeek.map((day) => (
          <div key={day} className="flex items-center gap-2">
            <Checkbox
              id={`${id}-${day}`}
              checked={value.includes(day)}
              onCheckedChange={(checked) =>
                onChange(checked ? [...value, day] : value.filter((other) => other !== day))
              }
            />
            <Label htmlFor={`${id}-${day}`}>{weekDays[day].name}</Label>
          </div>
        ))}
      </div>
      <FieldError id={`${id}-error`} message={error} />
    </fieldset>
  )
}
