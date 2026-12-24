import { client, getStudyGoal, requestMagicLink, setStudyGoal } from '@repo/api-types'
import { getStudyGoalOptions, setStudyGoalMutation } from '@repo/api-types/react-query'
import { MutationObserver, QueryClient } from '@tanstack/react-query'
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import { fetchWithoutTimeLimit } from './api-client'
import { ApiError } from './error'

const url = 'http://localhost:4000/api/study-goal'
const studyGoal = { examNoticeSlug: 'exemplo', examNoticeName: 'Exemplo', examDate: null }

function respondWith(body: string | null, init: ResponseInit) {
  const fetchMock = vi.fn(async (_request: Request) => new Response(body, init))
  vi.stubGlobal('fetch', fetchMock)
  return fetchMock
}

function loadStudyGoal() {
  return new QueryClient().fetchQuery(getStudyGoalOptions())
}

describe('API client', () => {
  beforeEach(() => {
    vi.spyOn(console, 'info').mockImplementation(() => {})
    vi.spyOn(console, 'error').mockImplementation(() => {})
  })
  afterEach(() => {
    vi.unstubAllGlobals()
    vi.restoreAllMocks()
  })

  it('calls the API with the session cookie', async () => {
    const fetchMock = respondWith(JSON.stringify(studyGoal), {
      status: 200,
      headers: { 'Content-Type': 'application/json' },
    })

    await expect(loadStudyGoal()).resolves.toEqual(studyGoal)

    const request = fetchMock.mock.calls[0]?.[0]
    expect(request).toMatchObject({ url, method: 'GET', credentials: 'include' })
  })

  it('keeps no header of its own that could carry a session between requests', () => {
    expect(client.getConfig().headers).toEqual(new Headers({ 'Content-Type': 'application/json' }))
  })

  it('returns null for a 204', async () => {
    respondWith(null, { status: 204, headers: { 'Content-Type': 'application/json' } })

    await expect(loadStudyGoal()).resolves.toBeNull()
  })

  it('returns null for a 204 when the browser gives it an empty stream', async () => {
    const response = new Response(null, { status: 204 })
    Object.defineProperty(response, 'body', { value: new ReadableStream() })
    vi.stubGlobal('fetch', async () => response)

    await expect(loadStudyGoal()).resolves.toBeNull()
  })

  it('throws an ApiError with what ProblemDetails says', async () => {
    const errors = { ExamDate: ['obrigatória'] }
    respondWith(
      JSON.stringify({ title: 'Bad Request', detail: 'A data da prova já passou.', errors }),
      {
        status: 400,
        statusText: 'Bad Request',
        headers: { 'Content-Type': 'application/problem+json' },
      },
    )
    const mutation = new MutationObserver(new QueryClient(), setStudyGoalMutation())

    const error = await mutation
      .mutate({ body: { examNoticeSlug: 'exemplo' } })
      .catch((thrown: unknown) => thrown)

    expect(error).toBeInstanceOf(ApiError)
    expect(error).toMatchObject({
      status: 400,
      statusText: 'Bad Request',
      url,
      method: 'PUT',
      error: true,
      message: 'A data da prova já passou.',
      detail: 'A data da prova já passou.',
      code: 400,
      errors,
    })
  })

  it('falls back to the ProblemDetails title', async () => {
    respondWith(JSON.stringify({ title: 'Unauthorized' }), { status: 401 })

    await expect(loadStudyGoal()).rejects.toMatchObject({ status: 401, message: 'Unauthorized' })
  })

  it.each(['<html>Bad Gateway</html>', '', 'null', '"down"'])(
    'keeps the status when the error body is %j',
    async (body) => {
      respondWith(body, { status: 502, statusText: 'Bad Gateway' })

      const error = await loadStudyGoal().catch((thrown: unknown) => thrown)

      expect(error).toBeInstanceOf(ApiError)
      expect(error).toMatchObject({ status: 502, code: 502, message: 'Bad Gateway', url })
    },
  )

  it('turns a network failure into an ApiError 500', async () => {
    vi.stubGlobal('fetch', vi.fn().mockRejectedValue(new TypeError('Failed to fetch')))

    const error = await loadStudyGoal().catch((thrown: unknown) => thrown)

    expect(error).toBeInstanceOf(ApiError)
    expect(error).toMatchObject({
      status: 500,
      statusText: 'Internal Server Error',
      message: 'Failed to fetch',
      detail: 'Failed to fetch',
      url,
      method: 'GET',
    })
  })

  it('turns an unreadable success body into an ApiError 500', async () => {
    respondWith('<html>', { status: 200, headers: { 'Content-Type': 'application/json' } })

    const error = await loadStudyGoal().catch((thrown: unknown) => thrown)

    expect(error).toBeInstanceOf(ApiError)
    expect(error).toMatchObject({ status: 500, url })
  })

  it('gives up on an API that does not answer', async () => {
    const giveUp = vi
      .spyOn(AbortSignal, 'timeout')
      .mockReturnValue(AbortSignal.abort(new DOMException('Too slow', 'TimeoutError')))
    vi.stubGlobal('fetch', (_request: Request, init?: RequestInit) =>
      Promise.reject(init?.signal?.reason),
    )

    const error = await loadStudyGoal().catch((thrown: unknown) => thrown)

    expect(giveUp).toHaveBeenCalledWith(20_000)
    expect(error).toBeInstanceOf(ApiError)
    expect(error).toMatchObject({ status: 500, message: 'Too slow', url })
  })

  it('waits for as long as a slow call needs', async () => {
    const giveUp = vi.spyOn(AbortSignal, 'timeout')
    respondWith(JSON.stringify(studyGoal), {
      status: 200,
      headers: { 'Content-Type': 'application/json' },
    })

    const { data } = await getStudyGoal({ fetch: fetchWithoutTimeLimit })

    expect(data).toEqual(studyGoal)
    expect(giveUp).not.toHaveBeenCalled()
  })

  it('leaves a cancelled request alone', async () => {
    vi.stubGlobal('fetch', (request: Request) => Promise.reject(request.signal.reason))

    const { error } = await getStudyGoal({ signal: AbortSignal.abort() })

    expect(error).toMatchObject({ name: 'AbortError' })
    expect(console.error).not.toHaveBeenCalled()
  })

  it('logs the outcome without what was sent', async () => {
    respondWith(null, { status: 202 })
    await requestMagicLink({ body: { email: 'ana@example.com' } })
    respondWith(null, { status: 404 })
    await setStudyGoal({ body: { examNoticeSlug: 'exemplo' } })

    const lines = [...vi.mocked(console.info).mock.calls, ...vi.mocked(console.error).mock.calls]
      .flat()
      .join('\n')
    expect(lines).toMatch(/HTTP Request Success method=POST url=\S+ status=202 duration=\d+/)
    expect(lines).toMatch(/HTTP Request Error method=PUT url=\S+ status=404 duration=\d+/)
    expect(lines).not.toContain('ana@example.com')
  })
})
