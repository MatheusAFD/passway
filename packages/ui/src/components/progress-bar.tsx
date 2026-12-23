import { cn } from '@/lib/utils'
import * as m from 'motion/react-m'

interface ProgressBarProps {
  share: number
  className?: string
}

export function ProgressBar({ share, className }: ProgressBarProps) {
  const filled = Math.min(1, Math.max(0, share))

  return (
    <div
      aria-hidden="true"
      className={cn('h-1.5 w-full overflow-hidden rounded-full bg-accent', className)}
    >
      <m.div
        className="h-full rounded-full bg-primary"
        initial={{ x: '-100%' }}
        animate={{ x: `${(filled - 1) * 100}%` }}
        transition={{ duration: 0.7, ease: [0.2, 0.8, 0.2, 1] }}
      />
    </div>
  )
}
