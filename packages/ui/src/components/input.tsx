import { cn } from '@/lib/utils'
import type { ComponentProps } from 'react'

interface InputProps extends ComponentProps<'input'> {}

export function Input(props: InputProps) {
  const { className, type, ...rest } = props

  return (
    <input
      type={type}
      className={cn(
        'flex h-10 w-full rounded-lg border border-input bg-card px-3 py-1 text-base transition-colors sm:text-sm pointer-coarse:h-11 file:border-0 file:bg-transparent file:text-sm file:font-medium file:text-foreground placeholder:text-muted-foreground aria-invalid:border-destructive disabled:cursor-not-allowed disabled:opacity-50',
        className,
      )}
      {...rest}
    />
  )
}
