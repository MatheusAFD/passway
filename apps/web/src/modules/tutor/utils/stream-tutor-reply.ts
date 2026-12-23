import { HttpStatusCodes } from '@/common/constants/http-status-code'
import { fetchEventStream } from '@/services/api-client'
import { ApiError } from '@/services/error'
import type {
  AskTutorRequest,
  TutorEvent,
  TutorEventTutorProposal,
  TutorSource,
  TutorTurnResponse,
} from '@repo/api-types'

interface AskOptions {
  body: AskTutorRequest
  signal: AbortSignal
  fetch: typeof fetch
  sseMaxRetryAttempts: number
  onSseError: (error: unknown) => void
}

export type AskForReply = (options: AskOptions) => Promise<{ stream: AsyncIterable<TutorEvent> }>

interface StreamTutorReplyParams {
  ask: AskForReply
  message: string
  signal: AbortSignal
  onText: (text: string) => void
  onSource: (source: TutorSource) => void
  onProposal?: (proposal: TutorEventTutorProposal) => void
}

export type TutorOutcome =
  | { status: 'done'; turn: TutorTurnResponse }
  | { status: 'stopped' }
  | { status: 'failed'; reason: string }

const explainedStatuses: number[] = [HttpStatusCodes.CONFLICT, HttpStatusCodes.TOO_MANY_REQUESTS]

function describeFailure(error: unknown) {
  return error instanceof ApiError && explainedStatuses.includes(error.status)
    ? error.detail
    : 'Não deu para responder agora. Tente de novo em instantes.'
}

export async function streamTutorReply({
  ask,
  message,
  signal,
  onText,
  onSource,
  onProposal,
}: StreamTutorReplyParams): Promise<TutorOutcome> {
  let failure: unknown
  let reply = ''
  const sources: TutorSource[] = []

  const { stream } = await ask({
    body: { message },
    signal,
    fetch: fetchEventStream,
    sseMaxRetryAttempts: 1,
    onSseError: (error) => {
      failure = error
    },
  })

  for await (const event of stream) {
    switch (event.type) {
      case 'done':
        return { status: 'done', turn: { id: event.turnId, message, reply: reply.trim(), sources } }
      case 'failed':
        return { status: 'failed', reason: event.message }
      case 'source':
        sources.push(event.source)
        onSource(event.source)
        break
      case 'proposal':
        onProposal?.(event)
        break
      case 'delta':
        reply += event.text
        onText(event.text)
        break
    }
  }

  return signal.aborted
    ? { status: 'stopped' }
    : { status: 'failed', reason: describeFailure(failure) }
}
