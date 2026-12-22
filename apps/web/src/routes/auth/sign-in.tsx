import { SignInForm } from '@/modules/auth/components/sign-in-form'
import { getSessionHeaders } from '@/modules/auth/utils/session-headers'
import { authService } from '@/services/http/auth'
import { createFileRoute, redirect } from '@tanstack/react-router'

export const Route = createFileRoute('/auth/sign-in')({
  beforeLoad: async () => {
    const [, session] = await authService.getSession(getSessionHeaders())
    if (session) throw redirect({ to: '/dashboard' })
  },
  component: SignInForm,
})
