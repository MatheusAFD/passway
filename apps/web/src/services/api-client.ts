import { HttpStatusCodes } from '@/common/constants/http-status-code'
import { logger } from '@/common/utils/logger'
import { env } from '@/env'
import { type ProblemDetails, client } from '@repo/api-types'
import { ApiError } from './error'

type ErrorBody = ProblemDetails & { errors?: Record<string, string[]> }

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

// Left alone, a 204 becomes an empty stream in Chrome and {} when it has a Content-Type.
function emptyNoContent(response: Response) {
  return response.status === HttpStatusCodes.NO_CONTENT
    ? new Response(null, { status: response.status })
    : response
}

function toApiError(body: unknown, response: Response | undefined, request: Request | undefined) {
  if (request?.signal.aborted) return body

  const { url, method } = request ?? {}

  // An ok response only gets here when its body could not be read.
  if (!response || response.ok) {
    return new ApiError({
      status: HttpStatusCodes.INTERNAL_SERVER_ERROR,
      statusText: 'Internal Server Error',
      url,
      method,
      message: body instanceof Error ? body.message : 'Unknown error',
    })
  }

  const problem: ErrorBody = typeof body === 'object' && body !== null ? body : {}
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

// The server shares this client between everyone's requests: a cookie or token here would leak.
client.setConfig({ baseUrl: env.VITE_API_URL, credentials: 'include' })
client.interceptors.request.use(logStart)
client.interceptors.response.use(logSuccess)
client.interceptors.response.use(emptyNoContent)
client.interceptors.error.use(toApiError)
client.interceptors.error.use(logError)
