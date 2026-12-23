import { AssistantSheet } from '@/modules/assistant/components/assistant-sheet'
import { useAuthActions } from '@/modules/auth/hooks/use-auth-actions'
import { resolveSession } from '@/modules/auth/utils/resolve-session'
import { getSessionHeaders } from '@/modules/auth/utils/session-headers'
import { getMe } from '@repo/api-types'
import { Button, buttonVariants } from '@repo/ui/components/button'
import { Link, Outlet, createFileRoute } from '@tanstack/react-router'
import { useState } from 'react'

export const Route = createFileRoute('/_authed')({
  beforeLoad: async () => ({
    session: resolveSession(await getMe({ headers: getSessionHeaders() })),
  }),
  component: AuthedLayout,
})

function AuthedLayout() {
  const { session } = Route.useRouteContext()
  const { signOut } = useAuthActions()
  const [error, setError] = useState<string | null>(null)

  return (
    <div className="min-h-screen bg-muted">
      <header className="flex flex-wrap items-center gap-x-4 gap-y-2 border-b bg-background px-6 py-4">
        <Link to="/dashboard" className="text-xl font-semibold">
          Passway
        </Link>
        <span className="min-w-0 flex-1 truncate text-right text-sm text-muted-foreground">
          {session.email}
        </span>
        <div className="flex w-full flex-wrap items-center justify-end gap-2 sm:w-auto">
          {error && (
            <span role="alert" className="text-sm text-destructive">
              {error}
            </span>
          )}
          <Link to="/ai-accounts" className={buttonVariants({ variant: 'ghost', size: 'sm' })}>
            Conectar IA
          </Link>
          <AssistantSheet />
          <Button variant="ghost" size="sm" onClick={async () => setError(await signOut())}>
            Sair
          </Button>
        </div>
      </header>

      <main className="mx-auto max-w-4xl px-6 py-8">
        <Outlet />
      </main>
    </div>
  )
}
