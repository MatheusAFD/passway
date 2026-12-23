import type { StudySessionResponse } from '@repo/api-types'
import { Check } from '@repo/ui/components/icons'
import { cn } from '@repo/ui/lib/utils'

interface DayPathProps {
  sessions: Pick<StudySessionResponse, 'id' | 'isCompleted'>[]
  nextSessionId: string | undefined
}

export function DayPath({ sessions, nextSessionId }: DayPathProps) {
  return (
    <div aria-hidden="true" className="flex items-end border-b-2 border-primary/40">
      {sessions.map(({ id, isCompleted }) => (
        <span
          key={id}
          className={cn(
            'mx-1.5 flex h-11 w-8 items-center justify-center rounded-t-full border-2 border-b-0 transition-colors duration-500 max-sm:mx-1 max-sm:h-9 max-sm:w-6.5',
            isCompleted && 'border-primary bg-primary text-primary-foreground',
            !isCompleted && id === nextSessionId && 'border-light bg-light',
            !isCompleted && id !== nextSessionId && 'border-primary/45',
          )}
        >
          {isCompleted && <Check strokeWidth={3} className="size-4 animate-stamp" />}
        </span>
      ))}
    </div>
  )
}
