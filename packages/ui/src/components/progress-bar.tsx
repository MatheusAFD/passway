import { cn } from '@/lib/utils'

interface ProgressBarProps {
  share: number
  className?: string
}

export function ProgressBar({ share, className }: ProgressBarProps) {
  return (
    <div
      aria-hidden="true"
      className={cn('h-1.5 w-full overflow-hidden rounded-full bg-accent', className)}
    >
      <div
        className="h-full rounded-full bg-primary transition-[width] duration-500 ease-out motion-reduce:transition-none"
        style={{ width: `${Math.min(1, Math.max(0, share)) * 100}%` }}
      />
    </div>
  )
}
