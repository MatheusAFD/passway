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
      <div className="flex flex-wrap gap-2">
        {daysOfWeek.map((day) => (
          <Label
            key={day}
            className="flex h-10 cursor-pointer items-center gap-2 rounded-lg border border-input bg-card px-2.5 font-normal has-data-[state=checked]:border-primary has-data-[state=checked]:bg-primary-soft pointer-coarse:h-11"
          >
            <Checkbox
              checked={value.includes(day)}
              onCheckedChange={(checked) =>
                onChange(checked ? [...value, day] : value.filter((other) => other !== day))
              }
            />
            {weekDays[day].name}
          </Label>
        ))}
      </div>
      <FieldError id={`${id}-error`} message={error} />
    </fieldset>
  )
}
