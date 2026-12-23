import { TutorMark } from '@/modules/tutor/components/tutor-mark'
import { Button } from '@repo/ui/components/button'
import {
  Sheet,
  SheetContent,
  SheetDescription,
  SheetHeader,
  SheetTitle,
  SheetTrigger,
} from '@repo/ui/components/sheet'
import { useHydrated } from '@tanstack/react-router'
import { useEffect, useRef, useState } from 'react'
import { AssistantConversation } from './assistant-conversation'

export function AssistantSheet() {
  const [isOpen, setIsOpen] = useState(false)
  const hydrated = useHydrated()
  const panelRef = useRef<HTMLDivElement>(null)

  useEffect(() => {
    function toggleWithShortcut(event: KeyboardEvent) {
      if (!(event.metaKey || event.ctrlKey) || event.key.toLowerCase() !== 'k') return
      event.preventDefault()
      setIsOpen((wasOpen) => !wasOpen)
    }
    document.addEventListener('keydown', toggleWithShortcut)
    return () => document.removeEventListener('keydown', toggleWithShortcut)
  }, [])

  return (
    <Sheet open={isOpen} onOpenChange={setIsOpen}>
      <SheetTrigger asChild>
        <Button
          variant="outline"
          size="sm"
          aria-keyshortcuts="Meta+K Control+K"
          className="relative rounded-xl lg:h-11 lg:justify-start lg:gap-3 lg:px-3"
        >
          <TutorMark className="size-[18px]" />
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
      </SheetTrigger>
      <SheetContent
        ref={panelRef}
        onOpenAutoFocus={(event) => {
          event.preventDefault()
          panelRef.current?.focus()
        }}
      >
        <SheetHeader>
          <SheetTitle className="flex items-center gap-2.5">
            <TutorMark className="size-6 text-primary" />
            Assistente
          </SheetTitle>
          <SheetDescription>
            Pergunte sobre a sua prova, o seu plano ou a matéria. Feito por IA, sem fonte conferida.
            Pode errar.
          </SheetDescription>
        </SheetHeader>
        <AssistantConversation panelRef={panelRef} onFollowSource={() => setIsOpen(false)} />
      </SheetContent>
    </Sheet>
  )
}
