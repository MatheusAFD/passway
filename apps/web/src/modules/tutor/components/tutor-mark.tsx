import { cn } from '@repo/ui/lib/utils'

interface TutorMarkProps {
  isThinking?: boolean
  isLit?: boolean
  className?: string
}

const arches = [
  { path: 'M10 21.5V15a2 2 0 0 1 4 0v6.5', delay: 'delay-0' },
  { path: 'M6.25 21.5V14a5.75 5.75 0 0 1 11.5 0v7.5', delay: '[animation-delay:180ms]' },
  { path: 'M2.5 21.5V12.5a9.5 9.5 0 0 1 19 0v9', delay: '[animation-delay:360ms]' },
]

export function TutorMark({ isThinking = false, isLit = false, className }: TutorMarkProps) {
  return (
    <svg
      aria-hidden="true"
      viewBox="0 0 24 24"
      fill="none"
      stroke="currentColor"
      strokeWidth={2}
      strokeLinecap="round"
      className={cn('size-5 shrink-0', className)}
    >
      {arches.map(({ path, delay }, index) => (
        <path
          key={path}
          d={path}
          pathLength={1}
          className={cn(
            'transition-[stroke] duration-500',
            (index === 0 || isLit) && 'stroke-light',
            delay,
            isThinking ? 'animate-listen' : 'animate-draw [stroke-dasharray:1]',
          )}
        />
      ))}
    </svg>
  )
}
