import { createFileRoute } from '@tanstack/react-router'

export const Route = createFileRoute('/_authed/dashboard')({ component: DashboardPage })

function DashboardPage() {
  return <h1 className="text-2xl font-semibold">Seu painel</h1>
}
