import { HttpStatusCodes } from '@/common/constants/http-status-code'
import type { ApiError } from '@/services/error'
import { authService } from '@/services/http/auth'
import type { MagicLinkRequest } from '@repo/api-types'
import { useQueryClient } from '@tanstack/react-query'
import { useRouter } from '@tanstack/react-router'

function toMessage(error: ApiError) {
  if (error.status === HttpStatusCodes.BAD_REQUEST) return error.message
  if (error.status === HttpStatusCodes.TOO_MANY_REQUESTS) {
    return 'Muitas tentativas seguidas. Espere um minuto e tente de novo.'
  }
  return 'Não deu certo agora. Tente de novo em instantes.'
}

export function useAuthActions() {
  const router = useRouter()
  const queryClient = useQueryClient()

  async function requestLink(data: MagicLinkRequest) {
    const [error] = await authService.requestLink(data)
    return error ? toMessage(error) : null
  }

  async function verify(token: string) {
    const [error] = await authService.verify({ token })
    if (error) return toMessage(error)
    queryClient.clear()
    await router.navigate({ to: '/dashboard', replace: true })
    return null
  }

  async function signOut() {
    const [error] = await authService.signOut()
    if (error) return toMessage(error)
    queryClient.clear()
    await router.navigate({ to: '/auth/sign-in' })
    return null
  }

  return { requestLink, verify, signOut }
}
