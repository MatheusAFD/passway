import { cn } from '@/lib/utils'
import type { ComponentProps } from 'react'

interface RadioProps extends Omit<ComponentProps<'input'>, 'type'> {}

export function Radio(props: RadioProps) {
  const { className, ...rest } = props

  return (
    <input
      type="radio"
      className={cn(
        'size-[18px] shrink-0 rounded-full accent-primary disabled:cursor-not-allowed disabled:opacity-50',
        className,
      )}
      {...rest}
    />
  )
}
