import { cn } from '@/lib/utils'
import type { ComponentProps } from 'react'

interface RadioProps extends Omit<ComponentProps<'input'>, 'type'> {}

export function Radio(props: RadioProps) {
  const { className, ...rest } = props

  return (
    <input
      type="radio"
      className={cn(
        'h-4 w-4 shrink-0 accent-primary rounded-full focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-ring focus-visible:ring-offset-2 disabled:cursor-not-allowed disabled:opacity-50',
        className,
      )}
      {...rest}
    />
  )
}
