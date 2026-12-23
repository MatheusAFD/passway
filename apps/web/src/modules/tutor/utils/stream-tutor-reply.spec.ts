import '@/services/api-client'
import { type TutorEventTutorProposal, askAssistant, askTutor } from '@repo/api-types'
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import { streamTutorReply } from './stream-tutor-reply'

const questionId = '0193a5a0-0000-7000-8000-000000000001'
const turnId = '0193a5a0-0000-7000-8000-000000000002'
const fallbackReason = 'Não deu para responder agora. Tente de novo em instantes.'

function toEvents(...events: object[]) {
  return events.map((event) => `data: ${JSON.stringify(event)}\n\n`).join('')
}

function respondWith(respond: (request: Request) => Response | Promise<Response>) {
  const fetchMock = vi.fn(async (request: Request) => respond(request))
  vi.stubGlobal('fetch', fetchMock)
  return fetchMock
}

function streamOf(body: BodyInit) {
  return new Response(body, { headers: { 'Content-Type': 'text/event-stream' } })
}

function ask(onText = (_text: string) => {}, signal = new AbortController().signal) {
  return streamTutorReply({
    ask: (options) => askTutor({ ...options, path: { id: questionId } }),
    message: 'Por que errei?',
    signal,
    onText,
    onSource: () => {},
  })
}

describe('streamTutorReply', () => {
  beforeEach(() => {
    vi.spyOn(console, 'info').mockImplementation(() => {})
    vi.spyOn(console, 'error').mockImplementation(() => {})
  })
  afterEach(() => {
    vi.unstubAllGlobals()
    vi.restoreAllMocks()
  })

  it('gives each piece as it arrives and then the whole turn', async () => {
    const fetchMock = respondWith(() =>
      streamOf(
        toEvents(
          { type: 'delta', text: 'O item ' },
          { type: 'delta', text: 'troca a regra. ' },
          { type: 'done', turnId },
        ),
      ),
    )
    const pieces: string[] = []

    const outcome = await ask((text) => pieces.push(text))

    expect(pieces).toEqual(['O item ', 'troca a regra. '])
    expect(outcome).toEqual({
      status: 'done',
      turn: { id: turnId, message: 'Por que errei?', reply: 'O item troca a regra.', sources: [] },
    })
    const request = fetchMock.mock.calls[0]?.[0]
    expect(request).toMatchObject({
      url: `http://localhost:4000/api/practice/questions/${questionId}/tutor-turns`,
      method: 'POST',
      credentials: 'include',
    })
    await expect(request?.json()).resolves.toEqual({ message: 'Por que errei?' })
  })

  it('tells which data was read before the reply', async () => {
    const fetchMock = respondWith(() =>
      streamOf(
        toEvents(
          { type: 'source', source: 'StudyWeek' },
          { type: 'source', source: 'Progress' },
          { type: 'delta', text: 'Hoje tem crase.' },
          { type: 'done', turnId },
        ),
      ),
    )
    const sources: string[] = []

    const outcome = await streamTutorReply({
      ask: askAssistant,
      message: 'O que estudo hoje?',
      signal: new AbortController().signal,
      onText: () => {},
      onSource: (source) => sources.push(source),
    })

    expect(sources).toEqual(['StudyWeek', 'Progress'])
    expect(outcome).toEqual({
      status: 'done',
      turn: {
        id: turnId,
        message: 'O que estudo hoje?',
        reply: 'Hoje tem crase.',
        sources: ['StudyWeek', 'Progress'],
      },
    })
    expect(fetchMock.mock.calls[0]?.[0].url).toBe('http://localhost:4000/api/assistant/turns')
  })

  it('gives what the assistant proposes', async () => {
    respondWith(() =>
      streamOf(
        toEvents(
          { type: 'delta', text: 'Preparei a folga.' },
          { type: 'proposal', kind: 'DayOff', date: '2026-12-23' },
          { type: 'done', turnId },
        ),
      ),
    )
    const proposals: TutorEventTutorProposal[] = []

    const outcome = await streamTutorReply({
      ask: askAssistant,
      message: 'Quero folga hoje',
      signal: new AbortController().signal,
      onText: () => {},
      onSource: () => {},
      onProposal: (proposal) => proposals.push(proposal),
    })

    expect(proposals).toEqual([{ type: 'proposal', kind: 'DayOff', date: '2026-12-23' }])
    expect(outcome.status).toBe('done')
  })

  it('says why the tutor gave up', async () => {
    respondWith(() =>
      streamOf(
        toEvents({ type: 'delta', text: 'O' }, { type: 'failed', message: 'Parou no meio.' }),
      ),
    )

    await expect(ask()).resolves.toEqual({ status: 'failed', reason: 'Parou no meio.' })
  })

  it.each([409, 429])('shows what the API says on a %i', async (status) => {
    const fetchMock = respondWith(() => Response.json({ detail: 'Espere um minuto.' }, { status }))

    await expect(ask()).resolves.toEqual({ status: 'failed', reason: 'Espere um minuto.' })
    expect(fetchMock).toHaveBeenCalledTimes(1)
  })

  it.each([
    ['an unexpected error', () => new Response('Bad gateway', { status: 502 })],
    ['a lost connection', () => Promise.reject(new TypeError('Failed to fetch'))],
    ['a stream that ends early', () => streamOf(toEvents({ type: 'delta', text: 'O item' }))],
  ])('asks only once after %s', async (_name, respond) => {
    const fetchMock = respondWith(respond)

    await expect(ask()).resolves.toEqual({ status: 'failed', reason: fallbackReason })
    expect(fetchMock).toHaveBeenCalledTimes(1)
  })

  it('stops when the person asks to', async () => {
    const controller = new AbortController()
    respondWith(() =>
      streamOf(
        new ReadableStream({
          start(stream) {
            stream.enqueue(new TextEncoder().encode(toEvents({ type: 'delta', text: 'O item' })))
          },
        }),
      ),
    )

    const outcome = await ask(() => controller.abort(), controller.signal)

    expect(outcome).toEqual({ status: 'stopped' })
  })
})
