import { buttonVariants } from '@repo/ui/components/button'
import { Link, createFileRoute } from '@tanstack/react-router'

export const Route = createFileRoute('/')({ component: IndexPage })

function IndexPage() {
  return (
    <main className="flex min-h-dvh flex-col items-center justify-center gap-6 px-4 text-center">
      <h1 className="text-4xl font-semibold tracking-tight">Passway</h1>
      <p className="max-w-md text-muted-foreground">
        Estude para a sua prova a partir do edital, no ritmo que cabe na sua rotina.
      </p>
      <Link to="/dashboard" className={buttonVariants({ size: 'lg' })}>
        Começar
      </Link>
    </main>
  )
}
