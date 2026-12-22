import { ApiError } from '@/services/error'
import { isRedirect } from '@tanstack/react-router'
import { describe, expect, it } from 'vitest'
import { resolveSession } from './resolve-session'

function catchError(action: () => unknown) {
  try {
    action()
  } catch (error) {
    return error
  }
}

describe('resolveSession', () => {
  it('returns the session', () => {
    expect(resolveSession([null, { email: 'ana@example.com' }])).toEqual({
      email: 'ana@example.com',
    })
  })

  it('redirects to sign in when the api answers 401', () => {
    const thrown = catchError(() => resolveSession([new ApiError({ status: 401 }), null]))

    expect(isRedirect(thrown)).toBe(true)
    expect(thrown).toMatchObject({ options: { to: '/auth/sign-in' } })
  })

  it('rethrows other errors instead of treating them as signed out', () => {
    const error = new ApiError({ status: 500 })

    expect(catchError(() => resolveSession([error, null]))).toBe(error)
  })
})
