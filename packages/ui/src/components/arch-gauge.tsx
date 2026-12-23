import { cn } from '@/lib/utils'

interface ArchGaugeProps {
  share: number
  className?: string
}

const archPath = 'M5 56V23a19 19 0 0 1 38 0v33'

export function ArchGauge({ share, className }: ArchGaugeProps) {
  const filled = Math.min(1, Math.max(0, share))

  return (
    <svg
      aria-hidden="true"
      viewBox="0 0 48 60"
      fill="none"
      strokeWidth={6}
      strokeLinecap="round"
      className={cn('h-15 w-12 shrink-0', className)}
    >
      <path d={archPath} className="stroke-accent" />
      {filled > 0 && (
        <path
          d={archPath}
          pathLength={1}
          strokeDasharray="1 1"
          strokeDashoffset={1 - filled}
          className="animate-draw stroke-primary transition-[stroke-dashoffset] duration-700 ease-out-soft motion-reduce:transition-none"
        />
      )}
    </svg>
  )
}
