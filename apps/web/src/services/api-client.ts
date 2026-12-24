import { HttpStatusCodes } from '@/common/constants/http-status-code'
import { logger } from '@/common/utils/logger'
import { env } from '@/env'
import { type HttpValidationProblemDetails, client } from '@repo/api-types'
import { ApiError } from './error'

const maxWaitInMilliseconds = 20_000

const startTimes = new WeakMap<Request, number>()

function describeOutcome({ method, url }: Request, status: number, startTime = Date.now()) {
  return { method, url, status, duration: Date.now() - startTime }
}

function logStart(request: Request) {
  startTimes.set(request, Date.now())
  logger.info({ method: request.method, url: request.url }, 'HTTP Request Starting')
  return request
}

function logSuccess(response: Response, request: Request) {
  if (response.ok) {
    logger.info(
      describeOutcome(request, response.status, startTimes.get(request)),
      'HTTP Request Success',
    )
  }
  return response
}

function emptyNoContent(response: Response) {
  return response.status === HttpStatusCodes.NO_CONTENT
    ? new Response(null, { status: response.status })
    : response
}

function toApiError(body: unknown, response: Response | undefined, request: Request | undefined) {
  if (request?.signal.aborted) return body

  const { url, method } = request ?? {}

  if (!response || response.ok) {
    return new ApiError({
      status: HttpStatusCodes.INTERNAL_SERVER_ERROR,
      statusText: 'Internal Server Error',
      url,
      method,
      message: body instanceof Error ? body.message : 'Unknown error',
    })
  }

  const problem: HttpValidationProblemDetails =
    typeof body === 'object' && body !== null ? body : {}
  return new ApiError({
    status: response.status,
    statusText: response.statusText,
    url,
    method,
    error: true,
    message: problem.detail ?? problem.title ?? undefined,
    code: response.status,
    errors: problem.errors,
  })
}

function logError(error: unknown, _response: Response | undefined, request: Request | undefined) {
  if (error instanceof ApiError && request) {
    const outcome = describeOutcome(request, error.status, startTimes.get(request))
    logger.error({ ...outcome, message: error.message }, 'HTTP Request Error')
  }
  return error
}

function fetchWithTimeLimit(input: RequestInfo | URL, init?: RequestInit) {
  const request = new Request(input, init)
  const signal = AbortSignal.any([request.signal, AbortSignal.timeout(maxWaitInMilliseconds)])
  return fetch(request, { signal })
}

export function fetchWithoutTimeLimit(input: RequestInfo | URL, init?: RequestInit) {
  return fetch(input, init)
}

export async function fetchEventStream(input: RequestInfo | URL, init?: RequestInit) {
  const request = new Request(input, init)
  const response = await fetch(request)
  if (response.ok) return logSuccess(response, request)

  const body: unknown = await response.json().catch(() => undefined)
  throw logError(toApiError(body, response, request), response, request)
}

client.setConfig({
  baseUrl: env.VITE_API_URL,
  credentials: 'include',
  fetch: fetchWithTimeLimit,
})
client.interceptors.request.use(logStart)
client.interceptors.response.use(logSuccess)
client.interceptors.response.use(emptyNoContent)
client.interceptors.error.use(toApiError)
client.interceptors.error.use(logError)
