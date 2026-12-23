import { cn } from '@/lib/utils'
import type { ComponentProps } from 'react'

interface SkeletonProps extends ComponentProps<'div'> {}

export function Skeleton(props: SkeletonProps) {
  const { className, ...rest } = props

  return (
    <div
      aria-hidden="true"
      className={cn('animate-pulse rounded-lg bg-accent motion-reduce:animate-none', className)}
      {...rest}
    />
  )
}
