import { cn } from '@repo/ui/lib/utils'

interface PasswayMarkProps {
  className?: string
}

export function PasswayMark({ className }: PasswayMarkProps) {
  return (
    <svg aria-hidden="true" viewBox="0 0 24 24" fill="none" className={cn('size-6', className)}>
      <path
        d="M3.5 21.5V11a8.5 8.5 0 0 1 17 0v10.5"
        stroke="currentColor"
        strokeWidth={2.75}
        strokeLinecap="round"
      />
      <path d="M8.5 22.5v-11a3.5 3.5 0 0 1 7 0v11z" className="fill-light" />
    </svg>
  )
}
