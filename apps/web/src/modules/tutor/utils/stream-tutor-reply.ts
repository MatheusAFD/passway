import { HttpStatusCodes } from '@/common/constants/http-status-code'
import { fetchEventStream } from '@/services/api-client'
import { ApiError } from '@/services/error'
import { type TutorTurnResponse, askTutor } from '@repo/api-types'

interface StreamTutorReplyParams {
  questionId: string
  message: string
  signal: AbortSignal
  onText: (text: string) => void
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
  questionId,
  message,
  signal,
  onText,
}: StreamTutorReplyParams): Promise<TutorOutcome> {
  let failure: unknown
  let reply = ''

  const { stream } = await askTutor({
    path: { id: questionId },
    body: { message },
    signal,
    fetch: fetchEventStream,
    // The client would repeat the call forever by default, and each one is paid.
    sseMaxRetryAttempts: 1,
    onSseError: (error) => {
      failure = error
    },
  })

  for await (const event of stream) {
    if (event.type === 'done') {
      return { status: 'done', turn: { id: event.turnId, message, reply: reply.trim() } }
    }
    if (event.type === 'failed') return { status: 'failed', reason: event.message }

    reply += event.text
    onText(event.text)
  }

  return signal.aborted
    ? { status: 'stopped' }
    : { status: 'failed', reason: describeFailure(failure) }
}
