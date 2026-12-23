import { Input } from '@repo/ui/components/input'
import { Label } from '@repo/ui/components/label'
import { type ComponentProps, useId } from 'react'
import { FieldError } from './field-error'

interface TimeFieldsProps {
  startsAt: ComponentProps<'input'>
  endsAt: ComponentProps<'input'>
  startsAtError?: string
  endsAtError?: string
}

export function TimeFields({ startsAt, endsAt, startsAtError, endsAtError }: TimeFieldsProps) {
  const id = useId()
  const fields = [
    { name: 'start', label: 'Das', input: startsAt, error: startsAtError },
    { name: 'end', label: 'Às', input: endsAt, error: endsAtError },
  ]

  return (
    <div className="flex flex-wrap gap-4">
      {fields.map(({ name, label, input, error }) => (
        <div key={name} className="grid content-start gap-2">
          <Label htmlFor={`${id}-${name}`}>{label}</Label>
          <Input
            id={`${id}-${name}`}
            type="time"
            className="w-32"
            aria-invalid={!!error}
            aria-describedby={error && `${id}-${name}-error`}
            {...input}
          />
          <FieldError id={`${id}-${name}-error`} message={error} />
        </div>
      ))}
    </div>
  )
}
