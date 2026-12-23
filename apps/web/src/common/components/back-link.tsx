import { ChevronLeft } from '@repo/ui/components/icons'
import { Link, type LinkProps } from '@tanstack/react-router'
import type { ReactNode } from 'react'

interface BackLinkProps {
  to: LinkProps['to']
  children: ReactNode
}

export function BackLink({ to, children }: BackLinkProps) {
  return (
    <Link
      to={to}
      className="-ml-1 inline-flex items-center gap-1 text-sm text-muted-foreground underline-offset-4 hover:underline pointer-coarse:min-h-11"
    >
      <ChevronLeft aria-hidden="true" className="size-4" />
      {children}
    </Link>
  )
}
