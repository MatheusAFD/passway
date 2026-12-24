import { Input } from '@repo/ui/components/input'
import { Label } from '@repo/ui/components/label'
import { cn } from '@repo/ui/lib/utils'
import { type ComponentProps, useId } from 'react'

interface TextFieldProps extends ComponentProps<'input'> {
  label: string
  hint?: string
  problem?: string
  isHighlighted?: boolean
}

export function TextField({
  label,
  hint,
  problem,
  isHighlighted,
  className,
  ...inputProps
}: TextFieldProps) {
  const id = useId()
  const noteId = useId()
  const note = problem ?? hint

  return (
    <div className={cn('flex min-w-0 flex-col gap-1.5', className)}>
      <Label htmlFor={id}>{label}</Label>
      <Input
        id={id}
        aria-invalid={!!problem}
        aria-describedby={note ? noteId : undefined}
        className={cn(isHighlighted && 'bg-light-soft')}
        {...inputProps}
      />
      {note && (
        <p
          id={noteId}
          className={cn('text-xs', problem ? 'text-destructive' : 'text-muted-foreground')}
        >
          {note}
        </p>
      )}
    </div>
  )
}
