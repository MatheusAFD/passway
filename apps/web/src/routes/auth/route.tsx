import { Outlet, createFileRoute } from '@tanstack/react-router'

export const Route = createFileRoute('/auth')({ component: AuthLayout })

function AuthLayout() {
  return (
    <main className="flex min-h-screen items-center justify-center bg-muted px-4">
      <Outlet />
    </main>
  )
}
