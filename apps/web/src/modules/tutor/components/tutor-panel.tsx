import { askTutor } from '@repo/api-types'
import { getTutorTurnsOptions } from '@repo/api-types/react-query'
import { useQuery } from '@tanstack/react-query'
import { useEffect, useRef } from 'react'
import { useAskTutor } from '../hooks/use-ask-tutor'
import { TutorChat } from './tutor-chat'
import { TutorLoadError } from './tutor-load-error'

interface TutorPanelProps {
  questionId: string
  isCorrect: boolean
}

export function TutorPanel({ questionId, isCorrect }: TutorPanelProps) {
  const path = { id: questionId }
  const turnsOptions = getTutorTurnsOptions({ path })
  const { data: turns, isError, refetch } = useQuery(turnsOptions)
  const conversation = useAskTutor({
    turnsQueryKey: turnsOptions.queryKey,
    ask: (options) => askTutor({ ...options, path }),
  })
  const panelRef = useRef<HTMLElement>(null)

  useEffect(() => {
    panelRef.current?.focus()
  }, [])

  return (
    <section
      ref={panelRef}
      tabIndex={-1}
      aria-labelledby="tutor-title"
      className="space-y-4 border-t pt-4 outline-none"
    >
      <div>
        <h2 id="tutor-title" className="font-semibold">
          Tirar dúvida
        </h2>
        <p className="text-sm text-muted-foreground">
          Explicação feita por IA, sem fonte conferida. Pode errar.
        </p>
      </div>

      {isError && (
        <TutorLoadError
          message="Não deu para abrir a conversa desta questão."
          onRetry={() => refetch()}
        />
      )}

      {turns && (
        <TutorChat
          turns={turns}
          conversation={conversation}
          suggestions={[
            isCorrect ? 'Por que está certo?' : 'Por que errei?',
            'Explique o conceito',
            'Dê um exemplo',
          ]}
          panelRef={panelRef}
        />
      )}
    </section>
  )
}
