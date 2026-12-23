import { describe, expect, it } from 'vitest'
import { formatGreeting, formatMessageCount } from './format'

describe('formatGreeting', () => {
  it.each([
    ['2026-12-23T08:00:00Z', 'Bom dia'],
    ['2026-12-23T15:00:00Z', 'Boa tarde'],
    ['2026-12-23T21:00:00Z', 'Boa noite'],
    ['2026-12-23T03:30:00Z', 'Boa noite'],
  ])('greets at %s with "%s"', (now, expected) => {
    expect(formatGreeting(new Date(now))).toBe(expected)
  })
})

describe('formatMessageCount', () => {
  it.each([
    [1, '1 mensagem'],
    [6, '6 mensagens'],
  ])('counts %d as "%s"', (count, expected) => {
    expect(formatMessageCount(count)).toBe(expected)
  })
})
