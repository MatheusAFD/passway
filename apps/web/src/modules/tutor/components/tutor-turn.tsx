import type { TutorSource } from '@repo/api-types'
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
    <div className="space-y-2 break-words">
      <p className="text-sm">
        <span className="font-medium">Você:</span> {message}
      </p>
      <div className="rounded-md bg-muted p-4">
        <p className="text-sm font-medium">IA</p>
        <p className="whitespace-pre-line">{reply || describeProgress(sources)}</p>
      </div>
      {!isPending && sources.length > 0 && (
        <TutorSources sources={sources} onFollow={onFollowSource} />
      )}
    </div>
  )
}
