import { PageError } from '@/common/components/page-error'
import { HttpStatusCodes } from '@/common/constants/http-status-code'
import { ApiError } from '@/services/error'
import { getMe } from '@repo/api-types'
import { useRouter } from '@tanstack/react-router'
import { useEffect } from 'react'

const pauseBetweenChecks = 2000

export function RouteError() {
  const router = useRouter()

  useEffect(() => {
    const didLoadingFail = router.state.matches.some(({ status }) => status === 'error')
    if (!didLoadingFail) return

    const controller = new AbortController()
    let nextCheck: number | undefined

    async function checkApi() {
      const { error } = await getMe({ signal: controller.signal })
      if (controller.signal.aborted) return
      if (error instanceof ApiError && error.status >= HttpStatusCodes.INTERNAL_SERVER_ERROR) {
        nextCheck = window.setTimeout(checkApi, pauseBetweenChecks)
        return
      }
      await router.invalidate()
    }

    checkApi()
    return () => {
      controller.abort()
      window.clearTimeout(nextCheck)
    }
  }, [router])

  return <PageError />
}
