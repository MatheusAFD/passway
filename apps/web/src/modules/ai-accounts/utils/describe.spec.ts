import { describe, expect, it } from 'vitest'
import { describeNextStep } from './describe'

describe('describeNextStep', () => {
  it.each([
    ['Claude', 'NotInstalled', 'brew install --cask claude-code'],
    ['Claude', 'SignedOut', 'claude auth login --claudeai'],
    ['Claude', 'NotSubscription', 'claude auth login --claudeai'],
    ['ChatGpt', 'NotInstalled', 'brew install --cask codex'],
    ['ChatGpt', 'SignedOut', 'codex login'],
    ['ChatGpt', 'NotSubscription', 'codex login'],
  ] as const)('tells %s in state %s to run %s', (provider, status, command) => {
    expect(describeNextStep({ provider, status })?.command).toBe(command)
  })

  it.each(['Claude', 'ChatGpt'] as const)(
    'has nothing left to do for a connected %s',
    (provider) => {
      expect(describeNextStep({ provider, status: 'Connected' })).toBeNull()
    },
  )
})
