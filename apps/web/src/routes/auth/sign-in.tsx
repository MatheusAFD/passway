import { SignInForm } from '@/modules/auth/components/sign-in-form'
import { getSessionHeaders } from '@/modules/auth/utils/session-headers'
import { getMe } from '@repo/api-types'
import { createFileRoute, redirect } from '@tanstack/react-router'

export const Route = createFileRoute('/auth/sign-in')({
  beforeLoad: async () => {
    const { data: session } = await getMe({ headers: getSessionHeaders() })
    if (session) throw redirect({ to: '/dashboard' })
  },
  component: SignInForm,
})
