import { Button } from '@repo/ui/components/button'
import {
  Sheet,
  SheetContent,
  SheetDescription,
  SheetHeader,
  SheetTitle,
  SheetTrigger,
} from '@repo/ui/components/sheet'
import { useRef, useState } from 'react'
import { AssistantConversation } from './assistant-conversation'

export function AssistantSheet() {
  const [isOpen, setIsOpen] = useState(false)
  const panelRef = useRef<HTMLDivElement>(null)

  return (
    <Sheet open={isOpen} onOpenChange={setIsOpen}>
      <SheetTrigger asChild>
        <Button variant="outline" size="sm">
          Assistente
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
          <SheetTitle>Assistente</SheetTitle>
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
