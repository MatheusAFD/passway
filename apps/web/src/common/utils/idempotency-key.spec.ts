import { describe, expect, it } from 'vitest'
import { createIdempotencyKey } from './idempotency-key'

describe('createIdempotencyKey', () => {
  it('keeps the key while the same request is sent again', () => {
    const idempotencyKey = createIdempotencyKey()

    const first = idempotencyKey.getHeaders({ questionId: '1', choice: 'C' })

    expect(first['Idempotency-Key']).toMatch(/^[0-9a-f-]{36}$/)
    expect(idempotencyKey.getHeaders({ questionId: '1', choice: 'C' })).toEqual(first)
  })

  it('changes the key when the request changes', () => {
    const idempotencyKey = createIdempotencyKey()

    const first = idempotencyKey.getHeaders({ questionId: '1', choice: 'C' })

    expect(idempotencyKey.getHeaders({ questionId: '1', choice: 'E' })).not.toEqual(first)
  })

  it('changes the key after the request is done', () => {
    const idempotencyKey = createIdempotencyKey()
    const first = idempotencyKey.getHeaders({ minutes: 15 })

    idempotencyKey.renew()

    expect(idempotencyKey.getHeaders({ minutes: 15 })).not.toEqual(first)
  })
})
