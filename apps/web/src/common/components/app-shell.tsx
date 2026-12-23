import { AppNav } from '@/common/components/app-nav'
import { useFocusOnNavigation } from '@/common/hooks/use-focus-on-navigation'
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
    <div className="min-h-dvh lg:grid lg:grid-cols-[232px_minmax(0,1fr)]">
      <button
        type="button"
        className="fixed top-2 left-2 z-50 h-10 rounded-lg border bg-card px-4 text-sm font-medium not-focus:sr-only"
        onClick={() => mainRef.current?.focus()}
      >
        Ir para o conteúdo
      </button>
      <header className="flex h-14 items-center gap-1 border-b bg-card pr-2 pl-4 lg:sticky lg:top-0 lg:h-dvh lg:flex-col lg:items-stretch lg:gap-4 lg:border-r lg:border-b-0 lg:p-3">
        <Link
          to="/dashboard"
          className="mr-auto flex h-10 items-center rounded-lg font-semibold tracking-tight lg:mr-0 lg:px-2.5 lg:text-lg"
        >
          Passway
        </Link>
        {assistant}
        <AppNav />
        <div className="lg:mt-auto">{accountMenu}</div>
      </header>
      <main
        ref={mainRef}
        tabIndex={-1}
        className="mx-auto w-full min-w-0 max-w-6xl px-4 pt-6 pb-[calc(5.5rem+env(safe-area-inset-bottom))] outline-none lg:px-8 lg:pt-8 lg:pb-12"
      >
        {children}
      </main>
    </div>
  )
}
