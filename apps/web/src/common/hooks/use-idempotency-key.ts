import { useState } from 'react'
import { createIdempotencyKey } from '../utils/idempotency-key'

export function useIdempotencyKey() {
  const [idempotencyKey] = useState(createIdempotencyKey)

  return idempotencyKey
}
