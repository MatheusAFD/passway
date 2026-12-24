export function createIdempotencyKey() {
  let current: { request: string; key: string } | undefined

  return {
    getHeaders(body: object) {
      const request = JSON.stringify(body)
      if (current?.request !== request) current = { request, key: crypto.randomUUID() }
      return { 'Idempotency-Key': current.key }
    },
    renew() {
      current = undefined
    },
  }
}
