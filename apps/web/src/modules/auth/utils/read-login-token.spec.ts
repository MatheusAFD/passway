import { describe, expect, it } from 'vitest'
import { readLoginToken } from './read-login-token'

describe('readLoginToken', () => {
  it.each([
    ['#token=abc', 'abc'],
    ['token=abc', 'abc'],
    ['#token=', null],
    ['#other=abc', null],
    ['', null],
  ])('reads %j as %j', (hash, expected) => {
    expect(readLoginToken(hash)).toBe(expected)
  })
})
