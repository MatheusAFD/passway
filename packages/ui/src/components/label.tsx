import { cn } from '@/lib/utils'
import type { ComponentProps } from 'react'

interface LabelProps extends ComponentProps<'label'> {}

export function Label(props: LabelProps) {
  const { className, ...rest } = props

  return (
    // biome-ignore lint/a11y/noLabelWithoutControl: whoever uses it links the control with htmlFor
    <label
      className={cn(
        'text-sm font-medium leading-none peer-disabled:cursor-not-allowed peer-disabled:opacity-70',
        className,
      )}
      {...rest}
    />
  )
}
