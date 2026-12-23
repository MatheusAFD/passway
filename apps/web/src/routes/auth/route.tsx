import { PasswayMark } from '@/common/components/passway-mark'
import { Arches } from '@repo/ui/components/arches'
import { Outlet, createFileRoute } from '@tanstack/react-router'

export const Route = createFileRoute('/auth')({ component: AuthLayout })

function AuthLayout() {
  return (
    <main className="grid min-h-dvh grid-rows-[auto_1fr] lg:grid-cols-[1.1fr_1fr] lg:grid-rows-1">
      <div className="surface-deep relative flex flex-col justify-between overflow-clip px-6 py-6 lg:p-12">
        <Arches className="absolute bottom-0 left-1/2 w-[30rem] -translate-x-1/2 text-primary opacity-35 max-lg:top-0 lg:w-[min(46rem,54vw)]" />
        <p className="relative flex items-center gap-2.5 text-xl font-semibold tracking-tight [font-stretch:112%]">
          <PasswayMark className="size-7" />
          Passway
        </p>
        <p className="relative mt-10 max-w-md animate-rise text-2xl leading-snug font-semibold tracking-tight text-balance [font-stretch:108%] lg:mb-auto lg:text-4xl lg:leading-tight">
          Do edital à prova, uma sessão por vez.
        </p>
      </div>
      <div className="flex animate-rise items-center justify-center px-4 py-10">
        <Outlet />
      </div>
    </main>
  )
}
