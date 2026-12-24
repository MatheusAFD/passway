import { Input } from '@repo/ui/components/input'
import { type ComponentProps, useId } from 'react'

interface NumberFieldProps extends ComponentProps<'input'> {
  label: string
  subjectName: string
}

export function NumberField({ label, subjectName, ...inputProps }: NumberFieldProps) {
  const id = useId()

  return (
    <label htmlFor={id} className="flex items-center gap-2 text-sm text-muted-foreground">
      {label}
      <Input
        id={id}
        aria-label={`${label} de ${subjectName}`}
        className="w-18 text-foreground tabular-nums"
        {...inputProps}
      />
    </label>
  )
}
