import { afterEach, describe, expect, it, vi } from 'vitest'
import { FetchHttpClientAdapter } from './fetch-adapter'

function respondWith(body: string | null, init: ResponseInit) {
  vi.stubGlobal(
    'fetch',
    vi.fn(async () => new Response(body, init)),
  )
}

describe('FetchHttpClientAdapter', () => {
  afterEach(() => vi.unstubAllGlobals())

  const client = new FetchHttpClientAdapter('http://api.test')

  it.each([
    [200, ''],
    [204, null],
  ])('returns null data when a %i response has no body', async (status, body) => {
    respondWith(body, { status })

    const [error, response] = await client.request({ url: '/x', method: 'POST' })

    expect(error).toBeNull()
    expect(response).toMatchObject({ status, data: null })
  })

  it('returns the parsed body', async () => {
    respondWith('{"id":1}', { status: 200 })

    const [, response] = await client.request({ url: '/x', method: 'GET' })

    expect(response?.data).toEqual({ id: 1 })
  })

  it('reads detail and errors from ProblemDetails', async () => {
    const errors = { Email: ['obrigatório'] }
    respondWith(JSON.stringify({ title: 'Bad Request', detail: 'E-mail inválido.', errors }), {
      status: 400,
    })

    const [error] = await client.request({ url: '/x', method: 'POST' })

    expect(error).toMatchObject({ status: 400, message: 'E-mail inválido.', errors })
  })

  it('falls back to the ProblemDetails title', async () => {
    respondWith(JSON.stringify({ title: 'Too Many Requests' }), { status: 429 })

    const [error] = await client.request({ url: '/x', method: 'POST' })

    expect(error?.message).toBe('Too Many Requests')
  })
})
