import { Button } from '@repo/ui/components/button'
import { ChevronLeft } from '@repo/ui/components/icons'
import type { ReactNode } from 'react'

interface BackButtonProps {
  onClick: () => void
  children: ReactNode
}

export function BackButton({ onClick, children }: BackButtonProps) {
  return (
    <Button
      autoFocus
      variant="ghost"
      size="sm"
      className="-ml-2 self-start pl-2 text-muted-foreground"
      onClick={onClick}
    >
      <ChevronLeft aria-hidden="true" className="size-4" />
      {children}
    </Button>
  )
}
