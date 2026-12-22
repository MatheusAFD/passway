import { createIsomorphicFn } from '@tanstack/react-start'
import { getRequestHeader } from '@tanstack/react-start/server'

// The browser sends the cookie by itself; while rendering on the server we have to forward it.
export const getSessionHeaders = createIsomorphicFn()
  .server((): Record<string, string> => {
    const cookie = getRequestHeader('cookie')
    return cookie ? { cookie } : {}
  })
  .client((): Record<string, string> => ({}))
