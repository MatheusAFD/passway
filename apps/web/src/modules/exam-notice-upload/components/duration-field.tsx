import { Input } from '@repo/ui/components/input'
import { cn } from '@repo/ui/lib/utils'
import { useId } from 'react'
import type { DurationForm } from '../utils/rules'

interface DurationFieldProps {
  legend: string
  value: DurationForm
  problem?: string
  hint?: string
  isHighlighted?: boolean
  onChange: (value: DurationForm) => void
}

export function DurationField({
  legend,
  value,
  problem,
  hint,
  isHighlighted,
  onChange,
}: DurationFieldProps) {
  const noteId = useId()
  const inputId = useId()
  const note = problem ?? hint

  return (
    <fieldset aria-describedby={note ? noteId : undefined} className="min-w-0 space-y-1.5">
      <legend className="mb-1.5 text-sm font-medium">{legend}</legend>
      <div className="flex gap-4">
        {(
          [
            ['hours', 'horas'],
            ['minutes', 'min'],
          ] as const
        ).map(([part, unit]) => (
          <label
            key={part}
            htmlFor={`${inputId}-${part}`}
            className="flex items-center gap-2 text-sm text-muted-foreground"
          >
            <Input
              id={`${inputId}-${part}`}
              inputMode="numeric"
              value={value[part]}
              aria-invalid={!!problem}
              className={cn('w-20 text-foreground', isHighlighted && 'bg-light-soft')}
              onChange={(event) => onChange({ ...value, [part]: event.target.value })}
            />
            {unit}
          </label>
        ))}
      </div>
      {note && (
        <p
          id={noteId}
          className={cn('text-xs', problem ? 'text-destructive' : 'text-muted-foreground')}
        >
          {note}
        </p>
      )}
    </fieldset>
  )
}
