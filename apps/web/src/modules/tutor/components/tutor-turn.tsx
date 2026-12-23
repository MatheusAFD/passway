import type { TutorSource } from '@repo/api-types'
import { cn } from '@repo/ui/lib/utils'
import { TutorSources, sourcePages } from './tutor-sources'

interface TutorTurnProps {
  message: string
  reply: string
  sources: TutorSource[]
  isPending?: boolean
  onFollowSource?: () => void
}

function describeProgress(sources: TutorSource[]) {
  if (sources.length === 0) return 'Pensando…'
  return `Consultando: ${sources.map((source) => sourcePages[source].label).join(', ')}…`
}

export function TutorTurn({
  message,
  reply,
  sources,
  isPending = false,
  onFollowSource,
}: TutorTurnProps) {
  return (
    <div className="space-y-3 break-words">
      <p className="ml-auto w-fit max-w-[85%] rounded-xl bg-muted px-3.5 py-2 text-sm">
        <span className="sr-only">Você:</span> {message}
      </p>
      <div className="space-y-1.5 text-sm leading-relaxed">
        <p className="sr-only">IA</p>
        <p className={cn('whitespace-pre-line', !reply && 'text-muted-foreground')}>
          {reply || describeProgress(sources)}
        </p>
        {!isPending && sources.length > 0 && (
          <TutorSources sources={sources} onFollow={onFollowSource} />
        )}
      </div>
    </div>
  )
}
