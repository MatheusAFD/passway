import { cn } from '@/lib/utils'
import type { ComponentProps } from 'react'

interface TextareaProps extends ComponentProps<'textarea'> {}

export function Textarea(props: TextareaProps) {
  const { className, ...rest } = props

  return (
    <textarea
      className={cn(
        'field-sizing-content w-full rounded-lg border border-input bg-card px-3 py-2 text-base transition-colors sm:text-sm placeholder:text-muted-foreground aria-invalid:border-destructive disabled:cursor-not-allowed disabled:opacity-50',
        className,
      )}
      {...rest}
    />
  )
}
