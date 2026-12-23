import { AccountMenu } from '@/common/components/account-menu'
import { AppShell } from '@/common/components/app-shell'
import { AssistantLauncher } from '@/modules/assistant/components/assistant-launcher'
import { AssistantProvider } from '@/modules/assistant/components/assistant-provider'
import { useAuthActions } from '@/modules/auth/hooks/use-auth-actions'
import { resolveSession } from '@/modules/auth/utils/resolve-session'
import { getSessionHeaders } from '@/modules/auth/utils/session-headers'
import { getMe } from '@repo/api-types'
import { Outlet, createFileRoute } from '@tanstack/react-router'

export const Route = createFileRoute('/_authed')({
  beforeLoad: async () => ({
    session: resolveSession(await getMe({ headers: getSessionHeaders() })),
  }),
  component: AuthedLayout,
})

function AuthedLayout() {
  const { session } = Route.useRouteContext()
  const { signOut } = useAuthActions()

  return (
    <AssistantProvider>
      <AppShell
        assistant={<AssistantLauncher />}
        accountMenu={<AccountMenu email={session.email} onSignOut={signOut} />}
      >
        <Outlet />
      </AppShell>
    </AssistantProvider>
  )
}
