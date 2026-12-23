import { Outlet, createFileRoute } from '@tanstack/react-router'

export const Route = createFileRoute('/auth')({ component: AuthLayout })

function AuthLayout() {
  return (
    <main className="flex min-h-dvh items-center justify-center px-4 py-10">
      <Outlet />
    </main>
  )
}
