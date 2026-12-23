import { PasswayMark } from '@/common/components/passway-mark'
import { Arches } from '@repo/ui/components/arches'
import { buttonVariants } from '@repo/ui/components/button'
import { Link, createFileRoute } from '@tanstack/react-router'

export const Route = createFileRoute('/')({ component: IndexPage })

function IndexPage() {
  return (
    <main className="surface-deep relative flex min-h-dvh flex-col items-center overflow-clip px-4 pt-[18dvh] text-center">
      <Arches className="absolute bottom-0 left-1/2 w-[min(58rem,190vw)] -translate-x-1/2 text-primary opacity-30" />
      <div className="relative flex animate-rise flex-col items-center gap-6">
        <h1 className="flex items-center gap-4 text-5xl font-semibold tracking-tight [font-stretch:112%]">
          <PasswayMark className="size-12" />
          Passway
        </h1>
        <p className="max-w-md text-lg text-muted-foreground">
          Estude para a sua prova a partir do edital, no ritmo que cabe na sua rotina.
        </p>
        <Link to="/dashboard" className={buttonVariants({ size: 'lg' })}>
          Começar
        </Link>
      </div>
    </main>
  )
}
