import { TutorMark } from '@/modules/tutor/components/tutor-mark'
import { Button } from '@repo/ui/components/button'
import { Dialog, DialogContent, DialogDescription, DialogTitle } from '@repo/ui/components/dialog'
import { cn } from '@repo/ui/lib/utils'
import { useHydrated, useRouterState } from '@tanstack/react-router'
import { useEffect, useRef, useState } from 'react'
import { useAssistant } from '../hooks/use-assistant'
import { AssistantSearch } from './assistant-search'

export function AssistantLauncher() {
  const [isOpen, setIsOpen] = useState(false)
  const hydrated = useHydrated()
  const triggerRef = useRef<HTMLButtonElement>(null)
  const hasLeftRef = useRef(false)
  const { askTutor } = useAssistant()
  const isActive = useRouterState({
    select: ({ location }) => location.pathname.startsWith('/assistant'),
  })

  useEffect(() => {
    function toggleWithShortcut(event: KeyboardEvent) {
      if (!(event.metaKey || event.ctrlKey) || event.key.toLowerCase() !== 'k') return
      event.preventDefault()
      setIsOpen((current) => !current)
    }
    document.addEventListener('keydown', toggleWithShortcut)
    return () => document.removeEventListener('keydown', toggleWithShortcut)
  }, [])

  function leave() {
    hasLeftRef.current = true
    setIsOpen(false)
  }

  function returnFocus(event: Event) {
    event.preventDefault()
    if (!hasLeftRef.current) triggerRef.current?.focus()
    hasLeftRef.current = false
  }

  return (
    <>
      <Button
        ref={triggerRef}
        variant="outline"
        size="sm"
        aria-haspopup="dialog"
        aria-keyshortcuts="Meta+K Control+K"
        aria-current={isActive ? 'page' : undefined}
        className="relative isolate rounded-xl lg:h-11 lg:justify-start lg:gap-3 lg:px-3"
        onClick={() => setIsOpen(true)}
      >
        <span
          aria-hidden="true"
          className={cn(
            'absolute -inset-px -z-10 rounded-xl border border-light/60 bg-[radial-gradient(9rem_4rem_at_1.25rem_50%,color-mix(in_oklab,var(--light)_24%,transparent),transparent)] shadow-[0_0_1.5rem_-0.5rem_var(--light)] transition-[opacity,scale] duration-500 ease-out-soft',
            !isActive && 'scale-95 opacity-0',
          )}
        />
        <TutorMark isLit={isActive} isThinking={askTutor.isPending} className="size-[18px]" />
        Assistente
        {hydrated && (
          <span
            aria-hidden="true"
            className="ml-auto text-xs font-normal text-muted-foreground max-lg:hidden"
          >
            {/Mac/.test(navigator.userAgent) ? '⌘K' : 'Ctrl K'}
          </span>
        )}
      </Button>

      <Dialog open={isOpen} onOpenChange={setIsOpen}>
        <DialogContent
          onCloseAutoFocus={returnFocus}
          className="top-[14dvh] block max-w-2xl translate-y-0 overflow-hidden rounded-2xl p-0 max-sm:top-3 max-sm:w-[calc(100%-1.5rem)]"
        >
          <DialogTitle className="sr-only">Busca</DialogTitle>
          <DialogDescription className="sr-only">
            Digite para buscar no app ou perguntar ao assistente. Use as setas para escolher.
          </DialogDescription>
          <AssistantSearch onLeave={leave} />
        </DialogContent>
      </Dialog>
    </>
  )
}
