import { AppNav } from '@/common/components/app-nav'
import { PageBackdrop } from '@/common/components/page-backdrop'
import { PasswayMark } from '@/common/components/passway-mark'
import { useFocusOnNavigation } from '@/common/hooks/use-focus-on-navigation'
import { Arches } from '@repo/ui/components/arches'
import { Button } from '@repo/ui/components/button'
import { Link } from '@tanstack/react-router'
import { type ReactNode, useRef } from 'react'

interface AppShellProps {
  assistant: ReactNode
  accountMenu: ReactNode
  children: ReactNode
}

export function AppShell({ assistant, accountMenu, children }: AppShellProps) {
  const mainRef = useRef<HTMLElement>(null)
  useFocusOnNavigation(mainRef)

  return (
    <div className="min-h-dvh lg:grid lg:grid-cols-[240px_minmax(0,1fr)]">
      <PageBackdrop />
      <Button
        variant="outline"
        className="fixed top-2 left-2 z-50 not-focus:sr-only"
        onClick={() => mainRef.current?.focus()}
      >
        Ir para o conteúdo
      </Button>
      <header className="surface-deep relative flex h-14 items-center gap-1 pr-2 pl-4 lg:sticky lg:top-0 lg:h-dvh lg:flex-col lg:items-stretch lg:gap-5 lg:overflow-clip lg:p-3">
        <Arches className="absolute -bottom-2 left-1/2 w-[26rem] -translate-x-1/2 text-primary opacity-15 max-lg:hidden" />
        <Link
          to="/dashboard"
          className="relative mr-auto flex h-10 items-center gap-2.5 rounded-lg text-lg font-semibold tracking-tight [font-stretch:112%] lg:mt-1 lg:mr-0 lg:px-2"
        >
          <PasswayMark />
          Passway
        </Link>
        {assistant}
        <AppNav />
        <div className="relative lg:mt-auto">{accountMenu}</div>
      </header>
      <main
        ref={mainRef}
        tabIndex={-1}
        className="mx-auto w-full min-w-0 max-w-6xl px-4 pt-7 pb-[calc(5.5rem+env(safe-area-inset-bottom))] page-content outline-none lg:px-10 lg:pt-10 lg:pb-14"
      >
        {children}
      </main>
    </div>
  )
}
