import type { TutorSource } from '@repo/api-types'
import { TutorMark } from './tutor-mark'
import { TutorSources, sourcePages } from './tutor-sources'

interface TutorTurnProps {
  message: string
  reply: string
  sources: TutorSource[]
  isPending?: boolean
}

function describeProgress(sources: TutorSource[]) {
  if (sources.length === 0) return 'Pensando…'
  return `Consultando: ${sources.map((source) => sourcePages[source].label).join(', ')}…`
}

export function TutorTurn({ message, reply, sources, isPending = false }: TutorTurnProps) {
  return (
    <div className="space-y-3 break-words">
      <p className="ml-auto w-fit max-w-[85%] whitespace-pre-line rounded-2xl rounded-br-md bg-primary-soft px-4 py-2.5">
        <span className="sr-only">Você:</span> {message}
      </p>
      <div className="space-y-1.5 leading-relaxed">
        <p className="sr-only">IA</p>
        {reply ? (
          <p className="whitespace-pre-line">{reply}</p>
        ) : (
          <p className="flex items-center gap-2.5 text-muted-foreground">
            <TutorMark isThinking className="text-primary" />
            {describeProgress(sources)}
          </p>
        )}
        {!isPending && sources.length > 0 && <TutorSources sources={sources} />}
      </div>
    </div>
  )
}
